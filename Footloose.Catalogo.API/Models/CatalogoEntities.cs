using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Footloose.Catalogo.API.Models;

[Table("marcas")]
public class Marca
{
    [Key]
    [Column("id_marca")]
    public int IdMarca { get; set; }

    [Column("nombre")]
    public string Nombre { get; set; } = string.Empty;

    [Column("enlace")]
    public string? Enlace { get; set; }

    [Column("imagen_url")]
    public string? ImagenUrl { get; set; }

    [Column("activa")]
    public bool Activa { get; set; } = true;

    [Column("responsable_modulo")]
    public string ResponsableModulo { get; set; } = "Ronald";

    public ICollection<Producto> Productos { get; set; } = new List<Producto>();
}

[Table("categorias")]
public class Categoria
{
    [Key]
    [Column("id_categoria")]
    public int IdCategoria { get; set; }

    [Column("categoria_padre_id")]
    public int? CategoriaPadreId { get; set; }

    [ForeignKey("CategoriaPadreId")]
    public Categoria? CategoriaPadre { get; set; }

    [Column("nombre")]
    public string Nombre { get; set; } = string.Empty;

    [Column("seccion_menu")]
    public string? SeccionMenu { get; set; }

    [Column("agrupacion")]
    public string? Agrupacion { get; set; }

    [Column("enlace")]
    public string? Enlace { get; set; }

    [Column("imagen_url")]
    public string? ImagenUrl { get; set; }

    [Column("es_destacada_inicio")]
    public bool EsDestacadaInicio { get; set; }

    [Column("responsable_modulo")]
    public string ResponsableModulo { get; set; } = "Ronald";

    public ICollection<Categoria> SubCategorias { get; set; } = new List<Categoria>();
    public ICollection<ProductoCategoria> ProductosCategorias { get; set; } = new List<ProductoCategoria>();
}

[Table("productos")]
public class Producto
{
    [Key]
    [Column("id_producto")]
    public int IdProducto { get; set; }

    [Column("marca_id")]
    public int MarcaId { get; set; }

    [ForeignKey("MarcaId")]
    public Marca Marca { get; set; } = null!;

    [Column("sku_base")]
    public string SkuBase { get; set; } = string.Empty;

    [Column("nombre")]
    public string Nombre { get; set; } = string.Empty;

    [Column("descripcion")]
    public string? Descripcion { get; set; }

    [Column("precio_normal")]
    public decimal PrecioNormal { get; set; }

    [Column("precio_oferta")]
    public decimal? PrecioOferta { get; set; }

    [Column("precio_llevate_un_par")]
    public decimal? PrecioLlevateUnPar { get; set; }

    [Column("porcentaje_descuento")]
    public int? PorcentajeDescuento { get; set; }

    [Column("etiqueta_promocion")]
    public string? EtiquetaPromocion { get; set; }

    [Column("coleccion_bloque")]
    public string? ColeccionBloque { get; set; }

    [Column("imagen_principal")]
    public string? ImagenPrincipal { get; set; }

    [Column("fecha_lanzamiento")]
    public DateTime FechaLanzamiento { get; set; }

    [Column("activo")]
    public bool Activo { get; set; } = true;

    [Column("responsable_modulo")]
    public string ResponsableModulo { get; set; } = "Ronald";

    public ICollection<VarianteProducto> Variantes { get; set; } = new List<VarianteProducto>();
    public ICollection<ProductoCategoria> ProductosCategorias { get; set; } = new List<ProductoCategoria>();
    public ICollection<Opinion> Opiniones { get; set; } = new List<Opinion>();
    public ICollection<ImagenProducto> Imagenes { get; set; } = new List<ImagenProducto>();
    public ICollection<ProductoPromocion> ProductosPromociones { get; set; } = new List<ProductoPromocion>();
    public ICollection<ProductoVisto> ProductosVistos { get; set; } = new List<ProductoVisto>();
}

[Table("variantes_productos")]
public class VarianteProducto
{
    [Key]
    [Column("id_variante")]
    public int IdVariante { get; set; }

    [Column("producto_id")]
    public int ProductoId { get; set; }

    [ForeignKey("ProductoId")]
    public Producto Producto { get; set; } = null!;

    [Column("sku_variante")]
    public string? SkuVariante { get; set; }

    [Column("color")]
    public string Color { get; set; } = string.Empty;

    [Column("codigo_hex_color")]
    public string? CodigoHexColor { get; set; }

    [Column("talla")]
    public string Talla { get; set; } = string.Empty;

    [Column("stock")]
    public int Stock { get; set; }

    [Column("responsable_modulo")]
    public string ResponsableModulo { get; set; } = "Ronald";
}

[Table("productos_categorias")]
public class ProductoCategoria
{
    [Column("producto_id")]
    public int ProductoId { get; set; }

    [ForeignKey("ProductoId")]
    public Producto Producto { get; set; } = null!;

    [Column("categoria_id")]
    public int CategoriaId { get; set; }

    [ForeignKey("CategoriaId")]
    public Categoria Categoria { get; set; } = null!;

    [Column("responsable_modulo")]
    public string ResponsableModulo { get; set; } = "Ronald";
}

[Table("terminos_busqueda")]
public class TerminoBusqueda
{
    [Key]
    [Column("id_termino")]
    public int IdTermino { get; set; }

    [Column("termino")]
    public string Termino { get; set; } = string.Empty;

    [Column("posicion_ranking")]
    public int? PosicionRanking { get; set; }

    [Column("cantidad_busquedas")]
    public int CantidadBusquedas { get; set; }

    [Column("responsable_modulo")]
    public string ResponsableModulo { get; set; } = "Ronald";
}

// ============================================================================
// NUEVAS ENTIDADES DEL GRUPO 1 (Catálogo, búsqueda y opiniones)
// ============================================================================

[Table("opiniones")]
public class Opinion
{
    [Key]
    [Column("id_opinion")]
    public int IdOpinion { get; set; }

    [Column("producto_id")]
    public int ProductoId { get; set; }

    [ForeignKey("ProductoId")]
    public Producto Producto { get; set; } = null!;

    [Column("nombre_cliente")]
    public string NombreCliente { get; set; } = string.Empty;

    [Column("calificacion")]
    public int Calificacion { get; set; }

    [Column("titulo")]
    public string? Titulo { get; set; }

    [Column("comentario")]
    public string Comentario { get; set; } = string.Empty;

    [Column("compra_verificada")]
    public bool CompraVerificada { get; set; } = true;

    [Column("fecha_publicacion")]
    public DateTime FechaPublicacion { get; set; } = DateTime.UtcNow;

    [Column("responsable_modulo")]
    public string ResponsableModulo { get; set; } = "Ronald";
}

[Table("imagenes_productos")]
public class ImagenProducto
{
    [Key]
    [Column("id_imagen")]
    public int IdImagen { get; set; }

    [Column("producto_id")]
    public int ProductoId { get; set; }

    [ForeignKey("ProductoId")]
    public Producto Producto { get; set; } = null!;

    [Column("color")]
    public string? Color { get; set; }

    [Column("url_imagen")]
    public string UrlImagen { get; set; } = string.Empty;

    [Column("orden_visualizacion")]
    public int OrdenVisualizacion { get; set; } = 1;

    [Column("es_principal")]
    public bool EsPrincipal { get; set; }

    [Column("responsable_modulo")]
    public string ResponsableModulo { get; set; } = "Ronald";
}

[Table("promociones")]
public class Promocion
{
    [Key]
    [Column("id_promocion")]
    public int IdPromocion { get; set; }

    [Column("nombre_campana")]
    public string NombreCampana { get; set; } = string.Empty;

    [Column("descripcion")]
    public string? Descripcion { get; set; }

    [Column("tipo_descuento")]
    public string TipoDescuento { get; set; } = string.Empty;

    [Column("valor_descuento")]
    public decimal ValorDescuento { get; set; }

    [Column("fecha_inicio")]
    public DateTime FechaInicio { get; set; }

    [Column("fecha_fin")]
    public DateTime FechaFin { get; set; }

    [Column("activa")]
    public bool Activa { get; set; } = true;

    [Column("responsable_modulo")]
    public string ResponsableModulo { get; set; } = "Ronald";

    public ICollection<ProductoPromocion> ProductosPromociones { get; set; } = new List<ProductoPromocion>();
}

[Table("productos_promociones")]
public class ProductoPromocion
{
    [Column("producto_id")]
    public int ProductoId { get; set; }

    [ForeignKey("ProductoId")]
    public Producto Producto { get; set; } = null!;

    [Column("promocion_id")]
    public int PromocionId { get; set; }

    [ForeignKey("PromocionId")]
    public Promocion Promocion { get; set; } = null!;

    [Column("etiqueta_destacada")]
    public string? EtiquetaDestacada { get; set; }

    [Column("responsable_modulo")]
    public string ResponsableModulo { get; set; } = "Ronald";
}

[Table("productos_vistos")]
public class ProductoVisto
{
    [Key]
    [Column("id_vista")]
    public int IdVista { get; set; }

    [Column("producto_id")]
    public int ProductoId { get; set; }

    [ForeignKey("ProductoId")]
    public Producto Producto { get; set; } = null!;

    [Column("cliente_id")]
    public Guid? ClienteId { get; set; }

    [Column("sesion_anonima")]
    public string? SesionAnonima { get; set; }

    [Column("fecha_vista")]
    public DateTime FechaVista { get; set; } = DateTime.UtcNow;

    [Column("responsable_modulo")]
    public string ResponsableModulo { get; set; } = "Ronald";
}