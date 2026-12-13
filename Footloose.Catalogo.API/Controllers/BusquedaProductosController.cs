using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Footloose.Catalogo.API.Data;

namespace Footloose.Catalogo.API.Controllers;

[ApiController]
[Route("api/v1/busqueda")]
[Tags("1. Búsqueda y Autocompletado (Servicios 1 - 3)")]
public class BusquedaProductosController : ControllerBase
{
    private readonly FootlooseDbContext _context;

    public BusquedaProductosController(FootlooseDbContext context)
    {
        _context = context;
    }

   // SERVICIO 1: Consultar términos más buscados
[HttpGet("terminos-mas-buscados")]
[EndpointSummary("Servicio 1: Consultar términos más buscados")]
[EndpointDescription("Regla de negocio: Muestra el listado de los 10 términos más buscados al activar el buscador vacío, ordenados por frecuencia de búsqueda.")]
public async Task<IActionResult> ConsultarTerminosMasBuscados()
{
    var terminos = await _context.TerminosBusqueda
        .OrderByDescending(t => t.CantidadBusquedas)
        .Take(10)
        .Select(t => new
        {
            termino = t.Termino,
            cantidadBusquedas = t.CantidadBusquedas
        })
        .ToListAsync();

    var resultado = terminos.Select((t, index) => new
    {
        posicion = index + 1,
        t.termino,
        t.cantidadBusquedas
    });

    return Ok(resultado);
}

// SERVICIO 2: Consultar sugerencias de búsqueda
[HttpGet("sugerencias")]
[EndpointSummary("Servicio 2: Consultar sugerencias de búsqueda")]
[EndpointDescription("Regla de negocio: Exige al menos 2 caracteres, normaliza tildes y caracteres especiales en minúsculas, y devuelve las sugerencias relacionadas con el texto ingresado cuando existan.")]
public async Task<IActionResult> ConsultarSugerenciasBusqueda([FromQuery] string? q)
{
    if (string.IsNullOrWhiteSpace(q) || q.Trim().Length < 2)
        return BadRequest(new { mensaje = "Debe ingresar al menos 2 caracteres para buscar sugerencias." });

    string filtroNormalizado = NormalizarTexto(q);

    var terminos = await _context.TerminosBusqueda
        .OrderByDescending(t => t.CantidadBusquedas)
        .Select(t => t.Termino)
        .ToListAsync();

    var sugerencias = terminos
        .Where(t => NormalizarTexto(t).Contains(filtroNormalizado))
        .Take(8)
        .ToList();

    return Ok(sugerencias);
}

// Método auxiliar privado
private static string NormalizarTexto(string texto)
{
    string sinTildes = new string(texto.Trim().ToLowerInvariant()
        .Normalize(System.Text.NormalizationForm.FormD)
        .Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
        .ToArray());

    return new string(sinTildes.Where(c => char.IsLetterOrDigit(c) || char.IsWhiteSpace(c)).ToArray());
}

// SERVICIO 3: Consultar productos sugeridos
[HttpGet("productos-sugeridos")]
[EndpointSummary("Servicio 3: Consultar productos sugeridos (Autocompletado visual)")]
[EndpointDescription("Regla de negocio: Recibe un texto de búsqueda, filtra productos activos con stock disponible, prioriza coincidencias al inicio del nombre, ofertas vigentes y mayor stock, y devuelve hasta 6 sugerencias con foto, nombre, precio mostrado y colores disponibles.")]
public async Task<IActionResult> ConsultarProductosSugeridos([FromQuery] string? textoBusqueda)
{
    if (string.IsNullOrWhiteSpace(textoBusqueda))
        return BadRequest(new { mensaje = "Debe ingresar un texto de búsqueda." });

    string filtroNormalizado = NormalizarTexto(textoBusqueda);

    var productosActivos = await _context.Productos
        .Include(p => p.Marca)
        .Include(p => p.Variantes)
        .Include(p => p.Imagenes)
        .Where(p => p.Activo && p.Variantes.Any(v => v.Stock > 0))
        .ToListAsync();

    var sugeridos = productosActivos
        .Select(p => new
        {
            Producto = p,
            NombreNorm = NormalizarTexto(p.Nombre),
            SkuNorm = NormalizarTexto(p.SkuBase),
            MarcaNorm = p.Marca != null ? NormalizarTexto(p.Marca.Nombre) : string.Empty
        })
        .Where(x => x.NombreNorm.Contains(filtroNormalizado) ||
                    x.SkuNorm.Contains(filtroNormalizado) ||
                    x.MarcaNorm.Contains(filtroNormalizado))
        // Criterios de sugerencia: 1) Empieza con el texto buscado, 2) Tiene oferta vigente, 3) Mayor stock disponible
        .OrderByDescending(x => x.NombreNorm.StartsWith(filtroNormalizado))
        .ThenByDescending(x => x.Producto.PrecioOferta.HasValue && x.Producto.PrecioOferta < x.Producto.PrecioNormal)
        .ThenByDescending(x => x.Producto.Variantes.Sum(v => v.Stock))
        .Take(6)
        .Select(x => new
        {
            foto = x.Producto.Imagenes
                .OrderByDescending(i => i.EsPrincipal)
                .ThenBy(i => i.OrdenVisualizacion)
                .Select(i => i.UrlImagen)
                .FirstOrDefault() ?? x.Producto.ImagenPrincipal,
            nombre = x.Producto.Nombre,
            precio = x.Producto.PrecioOferta ?? x.Producto.PrecioLlevateUnPar ?? x.Producto.PrecioNormal,
            colores = x.Producto.Variantes
                .Where(v => v.Stock > 0 && !string.IsNullOrWhiteSpace(v.Color))
                .Select(v => v.Color)
                .Distinct()
                .ToList()
        })
        .ToList();

    return Ok(sugeridos);
}
}