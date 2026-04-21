using System.Text.Json;
using App.Data.Entities;
using Bogus;
using Microsoft.EntityFrameworkCore;

namespace App.Data.Seed;

public sealed class DataSeeder
{
    private static readonly string[] EventThemes = ["Live Music", "Trivia Night", "Board Game Social", "Tech Meetup", "Art Workshop", "Morning Run Club"];
    private static readonly string[] ProductCategories = ["drinks", "snacks", "dairy", "fruits"];
    private static readonly string[] Companies = ["Diatom", "Northwind", "Contoso", "Fabrikam", "Pacific Retail", "Sunset Media"];
    private static readonly string[] LosAngelesLocations =
    [
        "Downtown Los Angeles",
        "Santa Monica",
        "Venice Beach",
        "Hollywood",
        "Pasadena",
        "Burbank",
        "Long Beach",
        "Glendale"
    ];

    public async Task SeedAsync(HybridSearchDbContext dbContext, int eventsCount, int productsCount, int documentsCount, CancellationToken ct = default)
    {
        await dbContext.Database.MigrateAsync(ct);

        // Always reseed to keep demo content deterministic and in English.
        dbContext.Events.RemoveRange(dbContext.Events);
        dbContext.Products.RemoveRange(dbContext.Products);
        dbContext.Documents.RemoveRange(dbContext.Documents);
        await dbContext.SaveChangesAsync(ct);

        var events = GenerateEvents(eventsCount);
        var products = GenerateProducts(productsCount);
        var documents = GenerateDocuments(documentsCount);

        await dbContext.Events.AddRangeAsync(events, ct);
        await dbContext.Products.AddRangeAsync(products, ct);
        await dbContext.Documents.AddRangeAsync(documents, ct);
        await dbContext.SaveChangesAsync(ct);
    }

    private static IEnumerable<EventEntity> GenerateEvents(int count)
    {
        var faker = new Faker("en_US");
        for (var i = 0; i < count; i++)
        {
            var dt = faker.Date.SoonOffset(120).UtcDateTime;
            yield return new EventEntity
            {
                Title = $"{faker.PickRandom(EventThemes)}: {faker.Company.CatchPhrase()}",
                Description = faker.Lorem.Paragraphs(2),
                Location = $"{faker.PickRandom(LosAngelesLocations)}, {faker.Address.StreetName()}",
                StartDateTimeUtc = dt,
                DayOfWeek = dt.DayOfWeek.ToString(),
                Month = dt.Month
            };
        }
    }

    private static IEnumerable<ProductEntity> GenerateProducts(int count)
    {
        var faker = new Faker("en_US");
        for (var i = 0; i < count; i++)
        {
            var isDrink = faker.Random.Bool(0.6f);
            var isOrange = faker.Random.Bool(0.25f);
            var isCarbonated = isDrink && faker.Random.Bool(0.4f);
            var flavorTags = new List<string>();

            if (isOrange)
            {
                flavorTags.Add("orange");
                flavorTags.Add("citrus");
            }

            if (isDrink && !isOrange)
            {
                var randomFlavor = faker.PickRandom("apple", "berry", "mint", "grape");
                flavorTags.Add(randomFlavor);
            }

            yield return new ProductEntity
            {
                Name = isDrink
                    ? $"{(isOrange ? "Orange" : "Fruit")} {(isCarbonated ? "Soda" : "Juice")}"
                    : faker.Commerce.ProductName(),
                Description = faker.Lorem.Sentence(20),
                Category = isDrink ? "drinks" : faker.PickRandom(ProductCategories),
                IsCarbonated = isCarbonated,
                AttributesJson = JsonSerializer.Serialize(new[]
                {
                    new { key = "volume_ml", value = faker.PickRandom(new[] { "250", "500", "1000" }) },
                    new { key = "origin", value = faker.Address.Country() }
                }),
                FlavorTags = JsonSerializer.Serialize(flavorTags.Distinct().ToArray())
            };
        }
    }

    private static IEnumerable<DocumentEntity> GenerateDocuments(int count)
    {
        var faker = new Faker("en_US");
        for (var i = 0; i < count; i++)
        {
            var date = faker.Date.BetweenOffset(DateTimeOffset.UtcNow.AddMonths(-10), DateTimeOffset.UtcNow).UtcDateTime;
            var company = faker.PickRandom(Companies);
            var docType = faker.Random.Bool(0.7f) ? "invoice" : "contract";
            var fileName = $"{docType}_{company.ToLowerInvariant()}_{date:yyyy_MM_dd}_{i + 1}.pdf";

            yield return new DocumentEntity
            {
                Title = docType == "invoice" ? $"Invoice for {company} - {date:MMMM yyyy}" : $"Contract with {company} ({date:MMMM yyyy})",
                Description = faker.Lorem.Sentence(16),
                FileName = fileName,
                FilePath = Path.Combine("storage", "pdfs", fileName).Replace("\\", "/"),
                Company = company.ToLowerInvariant(),
                DocType = docType,
                DocDateUtc = date
            };
        }
    }
}
