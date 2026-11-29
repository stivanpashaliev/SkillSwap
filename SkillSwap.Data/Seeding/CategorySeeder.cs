using Microsoft.EntityFrameworkCore;
using SkillSwap.Data.Models;

namespace SkillSwap.Data.Seeding
{
    public class CategorySeeder : ISeeder
    {
        public async Task SeedAsync(ApplicationDbContext dbContext)
        {
            var categories = new Category[]
            {
                new Category
                {
                    Name = "Programming",
                    Description = "Software development and programming languages."
                },
                new Category
                {
                    Name = "Design",
                    Description = "Graphic design, UI/UX and digital art."
                },
                new Category
                {
                    Name = "Languages",
                    Description = "Foreign language learning and communication."
                },
                new Category
                {
                    Name = "Music",
                    Description = "Musical instruments, singing and music theory."
                },
                new Category
                {
                    Name = "Business",
                    Description = "Entrepreneurship, management and finance."
                },
                new Category
                {
                    Name = "Marketing",
                    Description = "Digital marketing, advertising and social media."
                },
                new Category
                {
                    Name = "Photography",
                    Description = "Photography, videography and photo editing."
                },
                new Category
                {
                    Name = "Health & Fitness",
                    Description = "Physical activity, fitness and healthy habits."
                },
                new Category
                {
                    Name = "Cooking",
                    Description = "Cooking techniques and culinary skills."
                },
                new Category
                {
                    Name = "Personal Development",
                    Description = "Productivity, communication and personal growth."
                },
                new Category
                {
                    Name = "Science & Technology",
                    Description = "Science, engineering and modern technologies."
                },
                new Category
                {
                    Name = "Other",
                    Description = "Other skills and areas of expertise."
                }
            };

            var existingNames = await dbContext.Categories
                .Select(c => c.Name)
                .ToListAsync();

            var existingNamesSet = existingNames
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var newCategories = categories
                .Where(c => !existingNamesSet.Contains(c.Name))
                .ToList();

            if (newCategories.Count > 0)
            {
                await dbContext.Categories
                    .AddRangeAsync(newCategories);

                await dbContext.SaveChangesAsync();
            }
        }
    }
}