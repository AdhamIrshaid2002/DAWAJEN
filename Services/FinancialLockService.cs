
using System.Data;
using Dawajen.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Dawajen.Services;

public static class FinancialLockService
{
	public static async Task LockBarnAsync(
		ApplicationDbContext db,
		int barnId,
		CancellationToken cancellationToken = default)
	{
		if (barnId <= 0)
			throw new ArgumentOutOfRangeException(
				nameof(barnId));

		var transaction = db.Database.CurrentTransaction;

		if (transaction == null)
		{
			throw new InvalidOperationException(
				"يجب بدء معاملة SQL قبل طلب القفل المالي.");
		}

		var connection = db.Database.GetDbConnection();

		await using var command =
			connection.CreateCommand();

		command.Transaction =
			transaction.GetDbTransaction();

		command.CommandText = """
            DECLARE @result int;

            EXEC @result = sys.sp_getapplock
                @Resource = @resource,
                @LockMode = 'Exclusive',
                @LockOwner = 'Transaction',
                @LockTimeout = 10000;

            SELECT @result;
            """;

		command.CommandType = CommandType.Text;

		// مفتاح قفل مستقل لكل بركس
		var resource = command.CreateParameter();

		resource.ParameterName = "@resource";
		resource.Value = $"DAWAJEN:FINANCE:BARN:{barnId}";
		resource.DbType = DbType.String;
		resource.Size = 255;

		command.Parameters.Add(resource);

		var result = await command.ExecuteScalarAsync(
			cancellationToken);

		int code = Convert.ToInt32(result);

		// 0 أو 1 = تم الحصول على القفل
		// القيم السالبة تعني فشل الحصول عليه
		if (code < 0)
		{
			throw new InvalidOperationException(
				"تعذر الحصول على القفل المالي. " +
				"يرجى إعادة المحاولة بعد قليل. " +
				$"SQL lock result: {code}");
		}
	}
}
