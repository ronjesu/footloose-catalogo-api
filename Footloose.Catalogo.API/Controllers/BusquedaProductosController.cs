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

    [HttpGet("terminos-mas-buscados")]
    [EndpointSummary("Servicio 1: Consultar términos más buscados")]
    [EndpointDescription("Regla de negocio: Retorna el ranking de palabras clave más buscadas ordenadas ascendentemente por posicion_ranking.")]
    public async Task<IActionResult> ConsultarTerminosMasBuscados()
    {
        var terminos = await _context.TerminosBusqueda
            .Where(t => t.PosicionRanking != null)
            .OrderBy(t => t.PosicionRanking)
            .Select(t => new
            {
                posicion = t.PosicionRanking,
                termino = t.Termino
            })
            .ToListAsync();

        return Ok(terminos);
    }

    [HttpGet("sugerencias")]
    [EndpointSummary("Servicio 2: Consultar sugerencias de búsqueda")]
    [EndpointDescription("Regla de negocio: Filtra términos coincidentes con el texto ingresado, ordenados por popularidad (cantidad_busquedas), máximo 8 resultados.")]
    public async Task<IActionResult> ConsultarSugerencias([FromQuery] string? textoBusqueda)
    {
        if (string.IsNullOrWhiteSpace(textoBusqueda))
            return Ok(new List<string>());

        var filtro = textoBusqueda.Trim().ToLower();

        var sugerencias = await _context.TerminosBusqueda
            .Where(t => t.Termino.ToLower().Contains(filtro))
            .OrderByDescending(t => t.CantidadBusquedas)
            .Select(t => t.Termino)
            .Take(8)
            .ToListAsync();

        return Ok(sugerencias);
    }

    [HttpGet("productos-sugeridos")]
    [EndpointSummary("Servicio 3: Consultar productos sugeridos (Autocompletado visual)")]
    [EndpointDescription("Regla de negocio: Busca coincidencias en nombre, SKU o marca sobre productos activos y retorna hasta 6 resultados con imagen principal y colores disponibles.")]
    public async Task<IActionResult> ConsultarProductosSugeridos([FromQuery] string? textoBusqueda)
    {
        if (string.IsNullOrWhiteSpace(textoBusqueda))
            return Ok(new List<object>());

        var filtro = textoBusqueda.Trim().ToLower();

        var productos = await _context.Productos
            .Include(p => p.Marca)
            .Include(p => p.Variantes)
            .Include(p => p.Imagenes)
            .Where(p => p.Activo &&
                        (p.Nombre.ToLower().Contains(filtro) ||
                         p.SkuBase.ToLower().Contains(filtro) ||
                         p.Marca.Nombre.ToLower().Contains(filtro)))
            .Take(6)
            .Select(p => new
            {
                idProducto = p.IdProducto,
                sku = p.SkuBase,
                imagen = p.Imagenes
                    .OrderByDescending(i => i.EsPrincipal)
                    .ThenBy(i => i.OrdenVisualizacion)
                    .Select(i => i.UrlImagen)
                    .FirstOrDefault() ?? p.ImagenPrincipal,
                nombre = p.Nombre,
                marca = p.Marca.Nombre,
                precioNormal = p.PrecioNormal,
                precioMostrado = p.PrecioOferta ?? p.PrecioLlevateUnPar ?? p.PrecioNormal,
                colores = p.Variantes.Select(v => v.Color).Distinct().ToList()
            })
            .ToListAsync();

        return Ok(productos);
    }
}