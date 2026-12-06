
using Dawajen.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Dawajen.Services;

public static class IdentitySeeder
{
	public static async Task SeedAsync(
		IServiceProvider services)
	{
		using var scope = services.CreateScope();

		var roleManager = scope.ServiceProvider
			.GetRequiredService<RoleManager<IdentityRole>>();

		var userManager = scope.ServiceProvider
			.GetRequiredService<UserManager<ApplicationUser>>();

		// إنشاء الأدوار إن لم تكن موجودة
		string[] roles =
		{
			"SuperAdmin",
			"FarmOwner",
			"Employee"
		};

		foreach (var role in roles)
		{
			if (!await roleManager.RoleExistsAsync(role))
			{
				var roleResult = await roleManager.CreateAsync(
					new IdentityRole(role));

				if (!roleResult.Succeeded)
				{
					throw new InvalidOperationException(
						string.Join("; ",
							roleResult.Errors.Select(
								e => e.Description)));
				}
			}
		}

		// فحص وجود SuperAdmin محفوظ في SQL Server
		var existingAdmins =
			await userManager.GetUsersInRoleAsync("SuperAdmin");

		if (existingAdmins.Any())
		{
			// المدير موجود: لا نغيّر الحساب أو كلمة المرور
			return;
		}

		// نحتاج البيانات فقط عند إنشاء أول مدير
		var email = Environment.GetEnvironmentVariable(
			"DAWAJEN_ADMIN_EMAIL");

		var password = Environment.GetEnvironmentVariable(
			"DAWAJEN_ADMIN_PASSWORD");

		if (string.IsNullOrWhiteSpace(email) ||
			string.IsNullOrWhiteSpace(password))
		{
			throw new InvalidOperationException(
				"No SuperAdmin exists. Configure " +
				"DAWAJEN_ADMIN_EMAIL and " +
				"DAWAJEN_ADMIN_PASSWORD for initial setup.");
		}

		email = email.Trim();

		// منع منح صلاحية SuperAdmin تلقائياً
		// لحساب موجود مسبقاً بنفس البريد
		var existingUser =
			await userManager.FindByEmailAsync(email);

		if (existingUser != null)
		{
			throw new InvalidOperationException(
				"This admin email belongs to an existing user. " +
				"Resolve this account manually before setup.");
		}

		var admin = new ApplicationUser
		{
			UserName = email,
			Email = email,
			FullName = "System Administrator",
			EmailConfirmed = true
		};

		// Identity ينشئ PasswordHash بشكل آمن
		var createResult =
			await userManager.CreateAsync(admin, password);

		if (!createResult.Succeeded)
		{
			throw new InvalidOperationException(
				string.Join("; ",
					createResult.Errors.Select(
						e => e.Description)));
		}

		// منح صلاحيات المدير
		var addRoleResult =
			await userManager.AddToRoleAsync(
				admin, "SuperAdmin");

		if (!addRoleResult.Succeeded)
		{
			throw new InvalidOperationException(
				"Admin was created but role assignment failed: " +
				string.Join("; ",
					addRoleResult.Errors.Select(
						e => e.Description)));
		}
	}
}
