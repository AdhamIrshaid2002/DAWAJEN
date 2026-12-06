
using Dawajen.Data;
using Dawajen.Models;
using Microsoft.EntityFrameworkCore;

namespace Dawajen.Services;

public static class BarnSeeder
{
	public static async Task SeedAsync(IServiceProvider services)
	{
		using var scope = services.CreateScope();

		var db = scope.ServiceProvider
			.GetRequiredService<ApplicationDbContext>();

		for (int i = 1; i <= 20; i++)
		{
			string barnName = $"B{i:00}";

			bool exists = await db.Barns
				.AnyAsync(b => b.Name == barnName);

			if (!exists)
			{
				db.Barns.Add(new Barn
				{
					Name = barnName,
					Capacity = null, // سعة مفتوحة
					IsActive = true
				});
			}
		}

		await db.SaveChangesAsync();
	}
}
