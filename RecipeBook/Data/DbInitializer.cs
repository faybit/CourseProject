using Microsoft.EntityFrameworkCore;
using System.Linq;
using RecipeBook.Models;
using System.IO;

namespace RecipeBook.Data;

public static class DbInitializer
{
    public static void Initialize()
    {
        using var db = new AppDbContext();

        if (db.Database.IsSqlite())
            db.Database.EnsureCreated();
        else
            db.Database.Migrate();

        if (!db.Roles.Any())
        {
            db.Roles.AddRange(
                new Role { Name = "Пользователь" },
                new Role { Name = "Администратор" });
            db.SaveChanges();
        }

        if (!db.Difficulties.Any())
        {
            db.Difficulties.AddRange(
                new Difficulty { DifficultyName = "Не указана" },
                new Difficulty { DifficultyName = "Легко" },
                new Difficulty { DifficultyName = "Средне" },
                new Difficulty { DifficultyName = "Сложно" });
            db.SaveChanges();
        }

        if (!db.Categories.Any())
        {
            db.Categories.AddRange(
                new Category { CategoryName = "Супы" },
                new Category { CategoryName = "Салаты" },
                new Category { CategoryName = "Горячее" },
                new Category { CategoryName = "Выпечка" },
                new Category { CategoryName = "Десерты" },
                new Category { CategoryName = "Напитки" });
            db.SaveChanges();
        }

        if (!db.Users.Any())
        {
            db.Users.Add(new User
            {
                Login = "admin",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("admin123"),
                DisplayName = "Администратор",
                RoleID = db.Roles.First(r => r.Name == "Администратор").RoleID
            });
            db.SaveChanges();
        }

        SeedRecipes(db);
    }

    private static void SeedRecipes(AppDbContext db)
    {
        if (db.Recipes.Any()) return;                    

        var admin = db.Users.First(u => u.Login == "admin");

        AddRecipe(db, admin, "Борщ классический",
            "Наваристый суп со свёклой и говядиной.", 90, "Средне",
            new[] { "Супы", "Горячее" },
            new[] {
            ("Говядина", 500m, "г"),
            ("Свёкла", 2m, "шт"),
            ("Капуста", 300m, "г"),
            ("Картофель", 3m, "шт"),
            ("Морковь", 1m, "шт"),
            ("Томатная паста", 2m, "ст. л")
            },
            new[] { "Сварить бульон из говядины, 40 минут.",
                "Нарезать овощи соломкой.",
                "Обжарить морковь и лук с томатной пастой.",
                "Добавить овощи и зажарку в бульон, варить 20 минут.",
                "Подавать со сметаной." },
            "borsch.jpg");

        AddRecipe(db, admin, "Блины на молоке",
            "Тонкие блины к завтраку или чаю.", 30, "Легко",
            new[] { "Выпечка", "Десерты" },
            new[] {
            ("Мука", 200m, "г"),
            ("Молоко", 500m, "мл"),
            ("Яйца", 2m, "шт"),
            ("Сахар", 2m, "ст. л"),
            ("Соль", 1m, "щепотка"),
            ("Масло растительное", 3m, "ст. л")
            },
            new[] { "Взбить яйца с сахаром и солью.",
                "Влить молоко, всыпать муку, размешать до однородности.",
                "Добавить масло, дать тесту постоять 10 минут.",
                "Жарить по минуте с каждой стороны." },
            "bliny.jpg");

        AddRecipe(db, admin, "Шарлотка с яблоками",
            "Простой яблочный пирог к чаю.", 50, "Легко",
            new[] { "Выпечка", "Десерты" },
            new[] {
            ("Яблоки", 4m, "шт"),
            ("Мука", 150m, "г"),
            ("Сахар", 150m, "г"),
            ("Яйца", 3m, "шт"),
            ("Корица", 1m, "по вкусу")
            },
            new[] { "Взбить яйца с сахаром до пены.",
                "Всыпать муку, замесить тесто.",
                "Добавить нарезанные яблоки и корицу.",
                "Выпекать 35 минут при 180 °C." },
            "sharlotka.jpg");
    }

    private static void AddRecipe(AppDbContext db, User admin, string title, string description,
        int time, string difficultyName, string[] categories,
        (string Name, decimal Amount, string Unit)[] ingredients,
        string[] steps, string image)
    {
        var difficulty = db.Difficulties.FirstOrDefault(d => d.DifficultyName == difficultyName)
                         ?? db.Difficulties.First();

        var recipe = new Recipe
        {
            Title = title,
            Description = description,
            CookinTime = time,
            CreatedAt = DateTime.Now,
            Author = admin,
            Difficulty = difficulty
        };

        var asm = System.Reflection.Assembly.GetExecutingAssembly();
        using (var stream = asm.GetManifestResourceStream("seed." + image))
        {
            if (stream != null)
            {
                var folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", "Images");
                Directory.CreateDirectory(folder);
                var fileName = Guid.NewGuid() + Path.GetExtension(image);
                using (var file = File.Create(Path.Combine(folder, fileName))) stream.CopyTo(file);
                recipe.ImagePath = fileName;
            }
        }

        db.Recipes.Add(recipe);
        db.SaveChanges();                   

        foreach (var name in categories)
        {
            var category = db.Categories.First(c => c.CategoryName == name);
            db.Set<RecipeCategory>().Add(new RecipeCategory
            {
                RecipeID = recipe.RecipeID,
                CategoryID = category.CategoryID
            });
        }

        int order = 1;
        foreach (var (name, amount, unit) in ingredients)
        {
            var ingredient = db.Set<Ingredient>().FirstOrDefault(i => i.IngredientName == name);
            if (ingredient == null)
            {
                ingredient = new Ingredient { IngredientName = name };
                db.Set<Ingredient>().Add(ingredient);
                db.SaveChanges();
            }
            db.Set<RecipeIngredient>().Add(new RecipeIngredient
            {
                RecipeID = recipe.RecipeID,
                IngredientID = ingredient.IngredientID,
                Amount = amount,
                Unit = unit,
                SortOrder = order++
            });
        }

        int stepNumber = 1;
        foreach (var text in steps)
        {
            db.Set<RecipeStep>().Add(new RecipeStep
            {
                RecipeID = recipe.RecipeID,
                StepNumber = stepNumber++,
                Text = text
            });
        }

        db.SaveChanges();
    }
}