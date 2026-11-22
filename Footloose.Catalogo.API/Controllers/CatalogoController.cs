using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Footloose.Catalogo.API.Data;
using Footloose.Catalogo.API.Models;

namespace Footloose.Catalogo.API.Controllers;

[ApiController]
[Route("api/v1/catalogo")]
[Tags("2. Catálogo, Promociones, Historial y Opiniones (Servicios 4 - 11)")]
public class CatalogoController : ControllerBase
{
    private readonly FootlooseDbContext _context;

    public CatalogoController(FootlooseDbContext context)
    {
        _context = context;
    }

    [HttpGet("productos")]
    [EndpointSummary("Servicio 4: Consultar catálogo de productos con filtros dinámicos")]
    [EndpointDescription("Regla de negocio: Filtra productos activos por texto, categoría, marca, talla con stock > 0, color y rango de precios; incluye paginación, promociones activas y rating promedio.")]
    public async Task<IActionResult> ConsultarProductosCatalogo(
        [FromQuery] string? textoBusqueda,
        [FromQuery] string? categoria,
        [FromQuery] string? marca,
        [FromQuery] string? talla,
        [FromQuery] string? color,
        [FromQuery] decimal? precioMinimo,
        [FromQuery] decimal? precioMaximo,
        [FromQuery] string? orden = "relevancia",
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanioPagina = 12)
    {
        var query = _context.Productos
            .Include(p => p.Marca)
            .Include(p => p.Variantes)
            .Include(p => p.Opiniones)
            .Include(p => p.ProductosCategorias).ThenInclude(pc => pc.Categoria)
            .Include(p => p.ProductosPromociones).ThenInclude(pp => pp.Promocion)
            .Where(p => p.Activo)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(textoBusqueda))
        {
            var txt = textoBusqueda.Trim().ToLower();
            query = query.Where(p => p.Nombre.ToLower().Contains(txt) || p.SkuBase.ToLower().Contains(txt));
        }

        if (!string.IsNullOrWhiteSpace(categoria))
        {
            var cat = categoria.Trim().ToLower();
            query = query.Where(p => p.ProductosCategorias.Any(pc => pc.Categoria.Nombre.ToLower() == cat));
        }

        if (!string.IsNullOrWhiteSpace(marca))
        {
            var mrc = marca.Trim().ToLower();
            query = query.Where(p => p.Marca.Nombre.ToLower() == mrc);
        }

        if (!string.IsNullOrWhiteSpace(talla))
        {
            query = query.Where(p => p.Variantes.Any(v => v.Talla == talla && v.Stock > 0));
        }

        if (!string.IsNullOrWhiteSpace(color))
        {
            var col = color.Trim().ToLower();
            query = query.Where(p => p.Variantes.Any(v => v.Color.ToLower() == col));
        }

        if (precioMinimo.HasValue)
            query = query.Where(p => (p.PrecioOferta ?? p.PrecioNormal) >= precioMinimo.Value);

        if (precioMaximo.HasValue)
            query = query.Where(p => (p.PrecioOferta ?? p.PrecioNormal) <= precioMaximo.Value);

        query = orden?.ToLower() switch
        {
            "precio_asc" => query.OrderBy(p => p.PrecioOferta ?? p.PrecioNormal),
            "precio_desc" => query.OrderByDescending(p => p.PrecioOferta ?? p.PrecioNormal),
            "novedades" => query.OrderByDescending(p => p.FechaLanzamiento),
            _ => query.OrderBy(p => p.IdProducto)
        };

        var totalResultados = await query.CountAsync();

        var productos = await query
            .Skip((pagina - 1) * tamanioPagina)
            .Take(tamanioPagina)
            .Select(p => new
            {
                idProducto = p.IdProducto,
                sku = p.SkuBase,
                nombre = p.Nombre,
                marca = p.Marca.Nombre,
                imagen = p.ImagenPrincipal,
                precioNormal = p.PrecioNormal,
                precioOferta = p.PrecioOferta,
                precioLlevateUnPar = p.PrecioLlevateUnPar,
                porcentajeDescuento = p.PorcentajeDescuento,
                etiquetaPromocion = p.ProductosPromociones
                    .Where(pp => pp.Promocion.Activa)
                    .Select(pp => pp.EtiquetaDestacada)
                    .FirstOrDefault() ?? p.EtiquetaPromocion,
                calificacionPromedio = p.Opiniones.Any() ? Math.Round(p.Opiniones.Average(o => o.Calificacion), 1) : 0,
                totalOpiniones = p.Opiniones.Count,
                coloresDisponibles = p.Variantes.Select(v => new { v.Color, v.CodigoHexColor }).Distinct().ToList(),
                tallasDisponibles = p.Variantes.Where(v => v.Stock > 0).Select(v => v.Talla).Distinct().ToList()
            })
            .ToListAsync();

        return Ok(new
        {
            cantidadResultados = totalResultados,
            paginaActual = pagina,
            productos
        });
    }

    [HttpGet("categorias")]
    [EndpointSummary("Servicio 5: Consultar árbol de categorías y subcategorías")]
    [EndpointDescription("Regla de negocio: Si no se envía sección, retorna categorías raíz o destacadas en inicio; si se especifica sección (ej. Mujer, Hombre), retorna sus subcategorías agrupadas.")]
    public async Task<IActionResult> ConsultarCategorias([FromQuery] string? seccion)
    {
        if (string.IsNullOrWhiteSpace(seccion))
        {
            var principales = await _context.Categorias
                .Where(c => c.CategoriaPadreId == null || c.EsDestacadaInicio)
                .Select(c => new
                {
                    idCategoria = c.IdCategoria,
                    nombre = c.Nombre,
                    enlace = c.Enlace,
                    imagen = c.ImagenUrl,
                    esDestacadaInicio = c.EsDestacadaInicio
                })
                .ToListAsync();

            return Ok(principales);
        }

        var sec = seccion.Trim().ToLower();
        var subopciones = await _context.Categorias
            .Where(c => c.SeccionMenu != null && c.SeccionMenu.ToLower() == sec && c.CategoriaPadreId != null)
            .Select(c => new
            {
                idCategoria = c.IdCategoria,
                agrupacion = c.Agrupacion,
                nombre = c.Nombre,
                enlace = c.Enlace,
                imagen = c.ImagenUrl
            })
            .ToListAsync();

        return Ok(subopciones);
    }

    [HttpGet("marcas")]
    [EndpointSummary("Servicio 6: Consultar marcas comerciales activas")]
    [EndpointDescription("Regla de negocio: Lista todas las marcas habilitadas (activa = true) con su logotipo y enlace comercial.")]
    public async Task<IActionResult> ConsultarMarcas()
    {
        var marcas = await _context.Marcas
            .Where(m => m.Activa)
            .OrderBy(m => m.IdMarca)
            .Select(m => new
            {
                idMarca = m.IdMarca,
                nombre = m.Nombre,
                enlace = m.Enlace,
                imagen = m.ImagenUrl
            })
            .ToListAsync();

        return Ok(marcas);
    }

    [HttpGet("promociones")]
    [EndpointSummary("Servicio 7: Consultar campañas y bloques promocionales vigentes")]
    [EndpointDescription("Regla de negocio: Retorna campañas promocionales activas junto con los productos asociados y sus etiquetas destacadas.")]
    public async Task<IActionResult> ConsultarPromociones([FromQuery] bool soloActivas = true)
    {
        var query = _context.Promociones
            .Include(pr => pr.ProductosPromociones)
                .ThenInclude(pp => pp.Producto)
                    .ThenInclude(p => p.Marca)
            .AsQueryable();

        if (soloActivas)
            query = query.Where(pr => pr.Activa);

        var promociones = await query
            .Select(pr => new
            {
                idPromocion = pr.IdPromocion,
                nombreCampana = pr.NombreCampana,
                descripcion = pr.Descripcion,
                tipoDescuento = pr.TipoDescuento,
                valorDescuento = pr.ValorDescuento,
                fechaInicio = pr.FechaInicio,
                fechaFin = pr.FechaFin,
                productos = pr.ProductosPromociones.Select(pp => new
                {
                    idProducto = pp.Producto.IdProducto,
                    sku = pp.Producto.SkuBase,
                    nombre = pp.Producto.Nombre,
                    marca = pp.Producto.Marca.Nombre,
                    imagen = pp.Producto.ImagenPrincipal,
                    precioNormal = pp.Producto.PrecioNormal,
                    precioOferta = pp.Producto.PrecioOferta,
                    etiqueta = pp.EtiquetaDestacada
                }).ToList()
            })
            .ToListAsync();

        return Ok(promociones);
    }

    [HttpGet("productos/{idProducto:int}")]
    [EndpointSummary("Servicio 8: Consultar detalle completo de un producto (PDP)")]
    [EndpointDescription("Regla de negocio: Obtiene la ficha comercial completa por idProducto, galería ordenada de imágenes, matriz de variantes (talla/color/stock), promociones vigentes y resumen de calificaciones.")]
    public async Task<IActionResult> ConsultarDetalleProducto(int idProducto)
    {
        var producto = await _context.Productos
            .Include(p => p.Marca)
            .Include(p => p.Variantes)
            .Include(p => p.Imagenes)
            .Include(p => p.Opiniones)
            .Include(p => p.ProductosCategorias).ThenInclude(pc => pc.Categoria)
            .Include(p => p.ProductosPromociones).ThenInclude(pp => pp.Promocion)
            .FirstOrDefaultAsync(p => p.IdProducto == idProducto);

        if (producto == null)
            return NotFound(new { mensaje = $"No se encontró el producto con ID {idProducto}." });

        return Ok(new
        {
            idProducto = producto.IdProducto,
            sku = producto.SkuBase,
            nombre = producto.Nombre,
            descripcion = producto.Descripcion,
            marca = new { producto.Marca.IdMarca, producto.Marca.Nombre },
            precioNormal = producto.PrecioNormal,
            precioOferta = producto.PrecioOferta,
            precioLlevateUnPar = producto.PrecioLlevateUnPar,
            porcentajeDescuento = producto.PorcentajeDescuento,
            imagenPrincipal = producto.ImagenPrincipal,
            galeriaImagenes = producto.Imagenes
                .OrderBy(i => i.OrdenVisualizacion)
                .Select(i => new
                {
                    i.IdImagen,
                    i.Color,
                    i.UrlImagen,
                    i.OrdenVisualizacion,
                    i.EsPrincipal
                }).ToList(),
            variantes = producto.Variantes.Select(v => new
            {
                v.IdVariante,
                v.SkuVariante,
                v.Color,
                v.CodigoHexColor,
                v.Talla,
                v.Stock
            }).ToList(),
            promocionesActivas = producto.ProductosPromociones
                .Where(pp => pp.Promocion.Activa)
                .Select(pp => new
                {
                    pp.Promocion.IdPromocion,
                    pp.Promocion.NombreCampana,
                    pp.Promocion.TipoDescuento,
                    pp.Promocion.ValorDescuento,
                    pp.EtiquetaDestacada
                }).ToList(),
            resumenOpiniones = new
            {
                calificacionPromedio = producto.Opiniones.Any()
                    ? Math.Round(producto.Opiniones.Average(o => o.Calificacion), 1)
                    : 0,
                totalOpiniones = producto.Opiniones.Count
            }
        });
    }

    [HttpGet("productos-vistos")]
    [EndpointSummary("Servicio 9A: Consultar historial de productos vistos recientemente")]
    [EndpointDescription("Regla de negocio: Permite consultar productos vistos recientemente por clienteId autenticado o por sesionAnonima sin usuario registrado, ordenados del más reciente al más antiguo.")]
    public async Task<IActionResult> ConsultarProductosVistos(
        [FromQuery] Guid? clienteId,
        [FromQuery] string? sesionAnonima = "sess_demo_001",
        [FromQuery] int limite = 10)
    {
        var query = _context.ProductosVistos
            .Include(pv => pv.Producto)
                .ThenInclude(p => p.Marca)
            .AsQueryable();

        if (clienteId.HasValue)
            query = query.Where(pv => pv.ClienteId == clienteId.Value);
        else if (!string.IsNullOrWhiteSpace(sesionAnonima))
            query = query.Where(pv => pv.SesionAnonima == sesionAnonima);

        var historial = await query
            .OrderByDescending(pv => pv.FechaVista)
            .Take(limite)
            .Select(pv => new
            {
                idVista = pv.IdVista,
                fechaVista = pv.FechaVista,
                producto = new
                {
                    pv.Producto.IdProducto,
                    pv.Producto.SkuBase,
                    pv.Producto.Nombre,
                    marca = pv.Producto.Marca.Nombre,
                    pv.Producto.ImagenPrincipal,
                    pv.Producto.PrecioNormal,
                    pv.Producto.PrecioOferta
                }
            })
            .ToListAsync();

        return Ok(historial);
    }

    [HttpPost("productos-vistos")]
    [EndpointSummary("Servicio 9B: Registrar visualización de un producto")]
    [EndpointDescription("Regla de negocio: Registra una nueva vista de producto asociada a un clienteId o a un identificador de sesión anónima.")]
    public async Task<IActionResult> RegistrarProductoVisto([FromBody] RegistrarVistaRequest request)
    {
        var existeProducto = await _context.Productos.AnyAsync(p => p.IdProducto == request.ProductoId);
        if (!existeProducto)
            return NotFound(new { mensaje = $"El producto {request.ProductoId} no existe." });

        var nuevaVista = new ProductoVisto
        {
            ProductoId = request.ProductoId,
            ClienteId = request.ClienteId,
            SesionAnonima = string.IsNullOrWhiteSpace(request.SesionAnonima) ? "anonimo" : request.SesionAnonima,
            FechaVista = DateTime.UtcNow,
            ResponsableModulo = "Ronald"
        };

        _context.ProductosVistos.Add(nuevaVista);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(ConsultarProductosVistos), new { id = nuevaVista.IdVista }, new
        {
            mensaje = "Visualización registrada correctamente.",
            idVista = nuevaVista.IdVista,
            fechaVista = nuevaVista.FechaVista
        });
    }

    [HttpGet("productos/{idProducto:int}/opiniones")]
    [EndpointSummary("Servicio 10: Consultar opiniones y rating promedio de un producto")]
    [EndpointDescription("Regla de negocio: Lista todas las reseñas del producto ordenadas por fecha descendente y calcula dinámicamente el promedio de calificación.")]
    public async Task<IActionResult> ConsultarOpinionesProducto(int idProducto)
    {
        var existeProducto = await _context.Productos.AnyAsync(p => p.IdProducto == idProducto);
        if (!existeProducto)
            return NotFound(new { mensaje = $"El producto {idProducto} no existe." });

        var opiniones = await _context.Opiniones
            .Where(o => o.ProductoId == idProducto)
            .OrderByDescending(o => o.FechaPublicacion)
            .Select(o => new
            {
                idOpinion = o.IdOpinion,
                nombreCliente = o.NombreCliente,
                calificacion = o.Calificacion,
                titulo = o.Titulo,
                comentario = o.Comentario,
                compraVerificada = o.CompraVerificada,
                fechaPublicacion = o.FechaPublicacion
            })
            .ToListAsync();

        var promedio = opiniones.Any() ? Math.Round(opiniones.Average(o => o.calificacion), 1) : 0;

        return Ok(new
        {
            idProducto,
            calificacionPromedio = promedio,
            totalOpiniones = opiniones.Count,
            opiniones
        });
    }

    [HttpPost("productos/{idProducto:int}/opiniones")]
    [EndpointSummary("Servicio 11: Registrar nueva opinión / calificación de producto")]
    [EndpointDescription("Regla de negocio: Valida que la calificación esté entre 1 y 5 estrellas, verifica la existencia del producto y guarda la reseña en Supabase.")]
    public async Task<IActionResult> RegistrarOpinionProducto(int idProducto, [FromBody] CrearOpinionRequest request)
    {
        if (request.Calificacion < 1 || request.Calificacion > 5)
            return BadRequest(new { mensaje = "La calificación debe estar entre 1 y 5 estrellas." });

        var existeProducto = await _context.Productos.AnyAsync(p => p.IdProducto == idProducto);
        if (!existeProducto)
            return NotFound(new { mensaje = $"El producto {idProducto} no existe." });

        var nuevaOpinion = new Opinion
        {
            ProductoId = idProducto,
            NombreCliente = request.NombreCliente,
            Calificacion = request.Calificacion,
            Titulo = request.Titulo,
            Comentario = request.Comentario,
            CompraVerificada = request.CompraVerificada,
            FechaPublicacion = DateTime.UtcNow,
            ResponsableModulo = "Ronald"
        };

        _context.Opiniones.Add(nuevaOpinion);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(ConsultarOpinionesProducto), new { idProducto }, new
        {
            mensaje = "Opinión registrada exitosamente.",
            idOpinion = nuevaOpinion.IdOpinion,
            calificacion = nuevaOpinion.Calificacion,
            fechaPublicacion = nuevaOpinion.FechaPublicacion
        });
    }
}

public record RegistrarVistaRequest(int ProductoId, Guid? ClienteId, string? SesionAnonima);
public record CrearOpinionRequest(string NombreCliente, int Calificacion, string? Titulo, string Comentario, bool CompraVerificada = true);