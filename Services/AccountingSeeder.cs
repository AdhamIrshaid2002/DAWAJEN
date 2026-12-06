
using Dawajen.Data;
using Dawajen.Models;
using Microsoft.EntityFrameworkCore;

namespace Dawajen.Services;

public static class AccountingSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var templates =
            new (string Code, string Name,
                 string? ParentCode, string Type,
                 bool Posting)[]
        {
            // الأصول
            ("1000", "الأصول", null, "Asset", false),
            ("1100", "الأصول المتداولة", "1000", "Asset", false),
            ("1110", "الصندوق النقدي", "1100", "Asset", true),
            ("1120", "الحساب البنكي", "1100", "Asset", true),
            ("1130", "شيكات واردة برسم التحصيل", "1100", "Asset", true),
            ("1140", "ذمم العملاء", "1100", "Asset", true),
            ("1150", "مخزون الأعلاف", "1100", "Asset", true),
            ("1160", "مخزون الأدوية", "1100", "Asset", true),
            ("1170", "إنتاج دواجن تحت التربية", "1100", "Asset", true),

            ("1200", "الأصول الثابتة", "1000", "Asset", false),
            ("1210", "المباني والمنشآت", "1200", "Asset", true),
            ("1220", "المعدات والآلات", "1200", "Asset", true),
            ("1290", "مجمع الإهلاك", "1200", "Asset", true),

            // الالتزامات
            ("2000", "الالتزامات", null, "Liability", false),
            ("2100", "الذمم الدائنة", "2000", "Liability", false),
            ("2110", "ذمم الموردين", "2100", "Liability", true),
            ("2200", "الشيكات الصادرة", "2000", "Liability", false),
            ("2210", "شيكات صادرة قيد الصرف", "2200", "Liability", true),
            ("2300", "القروض", "2000", "Liability", true),

            // حقوق الملكية
            ("3000", "حقوق الملكية", null, "Equity", false),
            ("3100", "رأس المال", "3000", "Equity", true),
            ("3200", "الأرباح المحتجزة", "3000", "Equity", true),
            ("3300", "مسحوبات المالك", "3000", "Equity", true),

            // الإيرادات
            ("4000", "الإيرادات", null, "Revenue", false),
            ("4100", "مبيعات الدجاج", "4000", "Revenue", true),
            ("4200", "إيرادات أخرى", "4000", "Revenue", true),

            // تكاليف الإنتاج والمبيعات
            ("5000", "تكاليف الإنتاج والمبيعات", null, "Cost", false),
            ("5100", "تكلفة الصيصان", "5000", "Cost", true),
            ("5200", "تكلفة الأعلاف المستهلكة", "5000", "Cost", true),
            ("5300", "تكلفة الأدوية المستهلكة", "5000", "Cost", true),
            ("5400", "تكلفة الإنتاج المباع", "5000", "Cost", true),

            // المصاريف
            ("6000", "المصاريف", null, "Expense", false),
            ("6100", "الكهرباء", "6000", "Expense", true),
            ("6200", "المياه", "6000", "Expense", true),
            ("6300", "الأجور", "6000", "Expense", true),
            ("6400", "النقل", "6000", "Expense", true),
            ("6500", "الصيانة", "6000", "Expense", true),
            ("6600", "المصاريف البنكية", "6000", "Expense", true)
        };

        var barnIds = await db.Barns
            .AsNoTracking()
            .Select(b => b.Id)
            .ToListAsync();

        foreach (var barnId in barnIds)
        {
            var existingAccounts = await db.AccountingAccounts
                .Where(a => a.BarnId == barnId)
                .ToListAsync();

            var accounts = existingAccounts
                .ToDictionary(a => a.Code);

            foreach (var item in templates)
            {
                if (accounts.ContainsKey(item.Code))
                    continue;

                AccountingAccount? parent = null;

                if (item.ParentCode != null)
                {
                    parent = accounts[item.ParentCode];
                }

                var account = new AccountingAccount
                {
                    BarnId = barnId,
                    Code = item.Code,
                    Name = item.Name,
                    AccountType = item.Type,
                    Parent = parent,
                    IsPosting = item.Posting,
                    IsActive = true
                };

                db.AccountingAccounts.Add(account);
                accounts.Add(item.Code, account);
            }

            await db.SaveChangesAsync();
        }
    }
}
