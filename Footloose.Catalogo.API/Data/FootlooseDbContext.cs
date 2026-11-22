using Microsoft.EntityFrameworkCore;
using Footloose.Catalogo.API.Models;

namespace Footloose.Catalogo.API.Data;

public class FootlooseDbContext : DbContext
{
    public FootlooseDbContext(DbContextOptions<FootlooseDbContext> options) : base(options) { }

    public DbSet<Marca> Marcas { get; set; }
    public DbSet<Categoria> Categorias { get; set; }
    public DbSet<Producto> Productos { get; set; }
    public DbSet<VarianteProducto> VariantesProductos { get; set; }
    public DbSet<ProductoCategoria> ProductosCategorias { get; set; }
    public DbSet<TerminoBusqueda> TerminosBusqueda { get; set; }

    // Nuevas tablas Grupo 1
    public DbSet<Opinion> Opiniones { get; set; }
    public DbSet<ImagenProducto> ImagenesProductos { get; set; }
    public DbSet<Promocion> Promociones { get; set; }
    public DbSet<ProductoPromocion> ProductosPromociones { get; set; }
    public DbSet<ProductoVisto> ProductosVistos { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Clave primaria compuesta para productos_categorias
        modelBuilder.Entity<ProductoCategoria>()
            .HasKey(pc => new { pc.ProductoId, pc.CategoriaId });

        // Clave primaria compuesta para productos_promociones
        modelBuilder.Entity<ProductoPromocion>()
            .HasKey(pp => new { pp.ProductoId, pp.PromocionId });
    }
}