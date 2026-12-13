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
    [EndpointSummary("Servicio 4: Consultar catálogo de productos con filtros dinámicos y multiselección")]
    [EndpointDescription("Regla de negocio: Filtra productos activos permitiendo selección múltiple simultánea de categorías, marcas, tallas con stock > 0, colores y rango de precios; incluye paginación, promociones activas y rating promedio.")]
    public async Task<IActionResult> ConsultarProductosCatalogo(
        [FromQuery] string? textoBusqueda,
        [FromQuery] List<string>? categorias,
        [FromQuery] List<string>? marcas,
        [FromQuery] List<string>? tallas,
        [FromQuery] List<string>? colores,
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

        if (categorias != null && categorias.Any(c => !string.IsNullOrWhiteSpace(c)))
        {
            var catsNormalizadas = categorias
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c.Trim().ToLower())
                .ToList();

            query = query.Where(p => p.ProductosCategorias.Any(pc => catsNormalizadas.Contains(pc.Categoria.Nombre.ToLower())));
        }

        if (marcas != null && marcas.Any(m => !string.IsNullOrWhiteSpace(m)))
        {
            var marcasNormalizadas = marcas
                .Where(m => !string.IsNullOrWhiteSpace(m))
                .Select(m => m.Trim().ToLower())
                .ToList();

            query = query.Where(p => marcasNormalizadas.Contains(p.Marca.Nombre.ToLower()));
        }

        if (tallas != null && tallas.Any(t => !string.IsNullOrWhiteSpace(t)))
        {
            var tallasNormalizadas = tallas
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Select(t => t.Trim().ToLower())
                .ToList();

            query = query.Where(p => p.Variantes.Any(v => tallasNormalizadas.Contains(v.Talla.ToLower()) && v.Stock > 0));
        }

        if (colores != null && colores.Any(c => !string.IsNullOrWhiteSpace(c)))
        {
            var coloresNormalizados = colores
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c.Trim().ToLower())
                .ToList();

            query = query.Where(p => p.Variantes.Any(v => coloresNormalizados.Contains(v.Color.ToLower())));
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
    [EndpointSummary("Servicio 5: Consultar categorías y subcategorías del catálogo")]
    [EndpointDescription("Regla de negocio: Filtra categorías padre (categoriaPadreId = null) o las subcategorías asociadas a una categoría padre específica, permitiendo además filtrar por sección del menú o categorías destacadas.")]
    public async Task<IActionResult> ConsultarCategorias(
        [FromQuery] int? categoriaPadreId,
        [FromQuery] string? seccion,
        [FromQuery] bool soloDestacadas = false)
    {
        var query = _context.Categorias.AsQueryable();

        if (categoriaPadreId.HasValue)
        {
            query = query.Where(c => c.CategoriaPadreId == categoriaPadreId.Value);
        }
        else if (string.IsNullOrWhiteSpace(seccion) && !soloDestacadas)
        {
            query = query.Where(c => c.CategoriaPadreId == null);
        }

        if (!string.IsNullOrWhiteSpace(seccion))
        {
            var sec = seccion.Trim().ToLower();
            query = query.Where(c => c.SeccionMenu != null && c.SeccionMenu.ToLower() == sec);
        }

        if (soloDestacadas)
        {
            query = query.Where(c => c.EsDestacadaInicio);
        }

        var categorias = await query
            .OrderBy(c => c.CategoriaPadreId)
            .ThenBy(c => c.Nombre)
            .Select(c => new
            {
                idCategoria = c.IdCategoria,
                categoriaPadreId = c.CategoriaPadreId,
                seccionMenu = c.SeccionMenu,
                agrupacion = c.Agrupacion,
                nombre = c.Nombre,
                enlace = c.Enlace,
                imagen = c.ImagenUrl,
                esDestacadaInicio = c.EsDestacadaInicio
            })
            .ToListAsync();

        return Ok(categorias);
    }

    
[HttpGet("marcas")]
    [EndpointSummary("Servicio 6: Consultar marcas comerciales activas según filtros seleccionados")]
    [EndpointDescription("Regla de negocio: Lista las marcas habilitadas (activa = true) filtradas dinámicamente según los demás criterios seleccionados en el catálogo (texto, categorías, tallas con stock, colores o rango de precios), incluyendo su logotipo, enlace y conteo de productos disponibles.")]
    public async Task<IActionResult> ConsultarMarcas(
        [FromQuery] string? textoBusqueda,
        [FromQuery] List<string>? categorias,
        [FromQuery] List<string>? tallas,
        [FromQuery] List<string>? colores,
        [FromQuery] decimal? precioMinimo,
        [FromQuery] decimal? precioMaximo,
        [FromQuery] bool soloConStock = false)
    {
        var productosQuery = _context.Productos
            .Where(p => p.Activo)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(textoBusqueda))
        {
            var txt = textoBusqueda.Trim().ToLower();
            productosQuery = productosQuery.Where(p => p.Nombre.ToLower().Contains(txt) || p.SkuBase.ToLower().Contains(txt));
        }

        if (categorias != null && categorias.Any(c => !string.IsNullOrWhiteSpace(c)))
        {
            var catsNorm = categorias.Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c.Trim().ToLower()).ToList();
            productosQuery = productosQuery.Where(p => p.ProductosCategorias.Any(pc => catsNorm.Contains(pc.Categoria.Nombre.ToLower())));
        }

        if (tallas != null && tallas.Any(t => !string.IsNullOrWhiteSpace(t)))
        {
            var tallasNorm = tallas.Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => t.Trim().ToLower()).ToList();
            productosQuery = productosQuery.Where(p => p.Variantes.Any(v => tallasNorm.Contains(v.Talla.ToLower()) && v.Stock > 0));
        }

        if (colores != null && colores.Any(c => !string.IsNullOrWhiteSpace(c)))
        {
            var coloresNorm = colores.Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c.Trim().ToLower()).ToList();
            productosQuery = productosQuery.Where(p => p.Variantes.Any(v => coloresNorm.Contains(v.Color.ToLower())));
        }

        if (precioMinimo.HasValue)
            productosQuery = productosQuery.Where(p => (p.PrecioOferta ?? p.PrecioNormal) >= precioMinimo.Value);

        if (precioMaximo.HasValue)
            productosQuery = productosQuery.Where(p => (p.PrecioOferta ?? p.PrecioNormal) <= precioMaximo.Value);

        if (soloConStock)
            productosQuery = productosQuery.Where(p => p.Variantes.Any(v => v.Stock > 0));

        bool hayFiltrosActivos =
            !string.IsNullOrWhiteSpace(textoBusqueda) ||
            (categorias != null && categorias.Any(c => !string.IsNullOrWhiteSpace(c))) ||
            (tallas != null && tallas.Any(t => !string.IsNullOrWhiteSpace(t))) ||
            (colores != null && colores.Any(c => !string.IsNullOrWhiteSpace(c))) ||
            precioMinimo.HasValue ||
            precioMaximo.HasValue ||
            soloConStock;

        var marcasQuery = _context.Marcas
            .Where(m => m.Activa)
            .Select(m => new
            {
                idMarca = m.IdMarca,
                nombre = m.Nombre,
                enlace = m.Enlace,
                imagen = m.ImagenUrl,
                totalProductos = productosQuery.Count(p => p.Marca.IdMarca == m.IdMarca)
            });

        if (hayFiltrosActivos)
        {
            marcasQuery = marcasQuery.Where(m => m.totalProductos > 0);
        }

        var marcas = await marcasQuery
            .OrderBy(m => m.idMarca)
            .ToListAsync();

        return Ok(marcas);
    }


[HttpGet("productos-bloque")]
    [EndpointSummary("Servicio 7: Consultar productos del bloque")]
    [EndpointDescription("Regla de negocio: Mostrar los productos activos correspondientes a los criterios del bloque consultado (categoría, colección, filtros adicionales y orden configurado), devolviendo imagen, nombre, precio, opciones de color y descuento cuando corresponda.")]
    public async Task<IActionResult> ConsultarProductosBloque(
        [FromQuery] string? categoria,
        [FromQuery] string? coleccion,
        [FromQuery] string? filtros,
        [FromQuery] string? orden = "relevancia")
    {
        var query = _context.Productos
            .Include(p => p.Marca)
            .Include(p => p.Variantes)
            .Include(p => p.ProductosCategorias).ThenInclude(pc => pc.Categoria)
            .Include(p => p.ProductosPromociones).ThenInclude(pp => pp.Promocion)
            .Where(p => p.Activo)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(categoria))
        {
            var cat = categoria.Trim().ToLower();
            query = query.Where(p => p.ProductosCategorias.Any(pc =>
                pc.Categoria.Nombre.ToLower().Contains(cat) ||
                (pc.Categoria.SeccionMenu != null && pc.Categoria.SeccionMenu.ToLower() == cat)));
        }

        if (!string.IsNullOrWhiteSpace(coleccion))
        {
            var col = coleccion.Trim().ToLower();
            query = query.Where(p =>
                p.Nombre.ToLower().Contains(col) ||
                p.Marca.Nombre.ToLower().Contains(col) ||
                p.ProductosPromociones.Any(pp => pp.Promocion.Activa && pp.Promocion.NombreCampana.ToLower().Contains(col)) ||
                p.ProductosCategorias.Any(pc => pc.Categoria.Agrupacion != null && pc.Categoria.Agrupacion.ToLower().Contains(col)));
        }

        if (!string.IsNullOrWhiteSpace(filtros))
        {
            var flt = filtros.Trim().ToLower();
            if (flt == "oferta" || flt == "descuento")
            {
                query = query.Where(p => p.PrecioOferta.HasValue && p.PrecioOferta < p.PrecioNormal);
            }
            else if (flt == "stock")
            {
                query = query.Where(p => p.Variantes.Any(v => v.Stock > 0));
            }
            else
            {
                query = query.Where(p =>
                    p.Nombre.ToLower().Contains(flt) ||
                    p.Marca.Nombre.ToLower().Contains(flt) ||
                    p.Variantes.Any(v => v.Color.ToLower().Contains(flt)));
            }
        }

        query = orden?.Trim().ToLower() switch
        {
            "precio_asc" => query.OrderBy(p => p.PrecioOferta ?? p.PrecioNormal),
            "precio_desc" => query.OrderByDescending(p => p.PrecioOferta ?? p.PrecioNormal),
            "novedades" => query.OrderByDescending(p => p.FechaLanzamiento),
            "descuento" => query.OrderByDescending(p => p.PorcentajeDescuento ?? 0),
            _ => query.OrderBy(p => p.IdProducto)
        };

        var productosBloque = await query
            .Take(12)
            .Select(p => new
            {
                imagen = p.ImagenPrincipal,
                nombre = p.Nombre,
                precio = p.PrecioOferta ?? p.PrecioNormal,
                opcionesColor = p.Variantes
                    .Where(v => !string.IsNullOrWhiteSpace(v.Color))
                    .Select(v => new { v.Color, v.CodigoHexColor })
                    .Distinct()
                    .ToList(),
                descuento = (p.PrecioOferta.HasValue && p.PrecioOferta < p.PrecioNormal)
                    ? new
                    {
                        precioNormal = p.PrecioNormal,
                        precioOferta = p.PrecioOferta,
                        porcentajeDescuento = p.PorcentajeDescuento
                    }
                    : null
            })
            .ToListAsync();

        return Ok(productosBloque);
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
    [EndpointDescription("Regla de negocio: Valida que exista una sesión activa (ClienteId), verifica que la calificación esté entre 1 y 5 estrellas y registra la reseña en Supabase.")]
    public async Task<IActionResult> RegistrarOpinionProducto(int idProducto, [FromBody] CrearOpinionRequest request)
    {
        if (!request.ClienteId.HasValue || request.ClienteId == Guid.Empty)
            return Unauthorized(new { mensaje = "Debe iniciar sesión activa para puntuar y dejar una opinión." });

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
            mensaje = "Opinión registrada exitosamente por usuario con sesión activa.",
            idOpinion = nuevaOpinion.IdOpinion,
            clienteId = request.ClienteId,
            calificacion = nuevaOpinion.Calificacion,
            fechaPublicacion = nuevaOpinion.FechaPublicacion
        });
    }
}

public record RegistrarVistaRequest(int ProductoId, Guid? ClienteId, string? SesionAnonima);
public record CrearOpinionRequest(Guid? ClienteId, string NombreCliente, int Calificacion, string? Titulo, string Comentario, bool CompraVerificada = true);