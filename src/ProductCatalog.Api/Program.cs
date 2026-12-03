
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var connectionString =
    builder.Configuration.GetConnectionString("CatalogDbConnection")
    ?? "Server=localhost,1433;Database=CatalogDb;User Id=sa;Password=DevOpsPass2026!#;TrustServerCertificate=True;";

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

// Créer la base et la table si elles n'existent pas
// Sauf pendant les tests
if (!app.Environment.IsEnvironment("Testing"))
{
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.EnsureCreated();
    }
}

// Vérifier que l'API fonctionne
app.MapGet("/health", () =>
    Results.Ok(new { status = "Healthy" }))
    .WithName("Health");

// Lire tous les produits
app.MapGet("/api/products", async (AppDbContext db) =>
{
    var products = await db.Products.ToListAsync();
    return Results.Ok(products);
})
.WithName("GetProducts");

// Ajouter un produit
app.MapPost("/api/products", async (
    CreateProductRequest request,
    AppDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(request.Name) || request.Price < 0)
    {
        return Results.BadRequest("Nom invalide ou prix négatif.");
    }

    var product = new Product
    {
        Name = request.Name,
        Description = request.Description,
        Price = request.Price
    };

    db.Products.Add(product);
    await db.SaveChangesAsync();

    return Results.Created($"/api/products/{product.Id}", product);
})
.WithName("CreateProduct");

// Action de Suppression ajoutée par mon collaborateur
app.MapDelete("/api/products/{id:int}", async (int id, AppDbContext db) =>
{
    var product = await db.Products.FindAsync(id);

    if (product is null)
    {
        return Results.NotFound(new
        {
            message = $"Aucun produit trouvé avec l'identifiant {id}."
        });
    }

    db.Products.Remove(product);
    await db.SaveChangesAsync();

    return Results.NoContent();
})
.WithName("DeleteProduct");

app.Run();

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
}

public record CreateProductRequest(
    string Name,
    string? Description,
    decimal Price);

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();
}

// Test des pull requests !!!

// Permet aux tests d'accéder à la classe Program
public partial class Program { }
