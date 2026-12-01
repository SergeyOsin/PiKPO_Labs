using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace FoodGraphQL.Models;

public class FoodProduct
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }
    
    [BsonElement("Name")]
    public string Name { get; set; } = null!;

    [BsonElement("Calories")]
    public int Calories { get; set; }

    [BsonElement("Protein")]
    public double Protein { get; set; }

    [BsonElement("Carbs")]
    public double Carbs { get; set; }

    [BsonElement("Fats")]
    public double Fats { get; set; }

    [BsonElement("Category")]
    public string Category { get; set; } = null!;

    [BsonElement("IsVegan")]
    public bool IsVegan { get; set; }

    [BsonElement("IsVegetarian")]
    public bool IsVegetarian { get; set; }

    [BsonElement("CreatedAt")]
    public DateTime CreatedAt { get; set; }

    [BsonIgnore]
    public NutritionInfo Nutrition => new()
    {
        Calories = Calories,
        Protein = Protein,
        Carbs = Carbs,
        Fats = Fats
    };

    [BsonIgnore]
    public DietaryInfo Dietary => new()
    {
        IsVegan = IsVegan,
        IsVegetarian = IsVegetarian
    };
}

public sealed class NutritionInfo
{
    public int Calories { get; init; }
    public double Protein { get; init; }
    public double Carbs { get; init; }
    public double Fats { get; init; }
}

public sealed class DietaryInfo
{
    public bool IsVegan { get; init; }
    public bool IsVegetarian { get; init; }
}