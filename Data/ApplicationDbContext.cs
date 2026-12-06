using Dawajen.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Dawajen.Data;

public class ApplicationDbContext
    : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Barn> Barns => Set<Barn>();
    public DbSet<FarmStockItem> FarmStockItems => Set<FarmStockItem>();
    public DbSet<FarmStockMovement> FarmStockMovements => Set<FarmStockMovement>();
    public DbSet<FarmGrowthRecord> FarmGrowthRecords => Set<FarmGrowthRecord>();
    public DbSet<FarmCycleExpense> FarmCycleExpenses => Set<FarmCycleExpense>();


    // فواتير المسودات وبنودها والشيكات المخططة
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();
    public DbSet<InvoiceChequeDraft> InvoiceChequeDrafts => Set<InvoiceChequeDraft>();

	public DbSet<CashVoucher> CashVouchers
		=> Set<CashVoucher>();

	public DbSet<PartyOpeningBalance> PartyOpeningBalances
		=> Set<PartyOpeningBalance>();


	public DbSet<Cheque> Cheques
		=> Set<Cheque>();



	public DbSet<OpeningBalance> OpeningBalances
		=> Set<OpeningBalance>();


	public DbSet<MoneyTransfer> MoneyTransfers
		=> Set<MoneyTransfer>();


	public DbSet<AccountingAccount> AccountingAccounts
        => Set<AccountingAccount>();

    public DbSet<Party> Parties => Set<Party>();

    public DbSet<DailyMortality> DailyMortalities
        => Set<DailyMortality>();

    public DbSet<ProductionCycle> ProductionCycles
        => Set<ProductionCycle>();

    public DbSet<BarnAssignment> BarnAssignments
        => Set<BarnAssignment>();

    public DbSet<JournalEntry> JournalEntries
        => Set<JournalEntry>();

    public DbSet<MoneyAccount> MoneyAccounts
        => Set<MoneyAccount>();

    public DbSet<JournalEntryLine> JournalEntryLines
        => Set<JournalEntryLine>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<FarmStockItem>(entity =>
        {
            entity.HasKey(x=>x.Id);
            entity.Property(x=>x.Code).HasMaxLength(50).IsRequired();
            entity.Property(x=>x.Name).HasMaxLength(150).IsRequired();
            entity.Property(x=>x.Category).HasMaxLength(30).IsRequired();
            entity.Property(x=>x.Unit).HasMaxLength(25).IsRequired();
            entity.Property(x=>x.QuantityOnHand).HasPrecision(18,3);
            entity.Property(x=>x.MinimumQuantity).HasPrecision(18,3);
            entity.Property(x=>x.AverageUnitCost).HasPrecision(18,4);
            entity.Property(x=>x.RowVersion).IsRowVersion();
            entity.HasOne(x=>x.Barn).WithMany().HasForeignKey(x=>x.BarnId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x=>new {x.BarnId,x.Code}).IsUnique().HasFilter("[IsDeleted] = 0");
            entity.ToTable(t=>{
                t.HasCheckConstraint("CK_FarmStockItem_Quantity","[QuantityOnHand] >= 0");
                t.HasCheckConstraint("CK_FarmStockItem_Minimum","[MinimumQuantity] >= 0");
                t.HasCheckConstraint("CK_FarmStockItem_Cost","[AverageUnitCost] >= 0");
            });
        });
        builder.Entity<FarmStockMovement>(entity =>
        {
            entity.HasKey(x=>x.Id);
            entity.Property(x=>x.Kind).HasMaxLength(15).IsRequired();
            entity.Property(x=>x.Quantity).HasPrecision(18,3);
            entity.Property(x=>x.UnitCost).HasPrecision(18,4);
            entity.Property(x=>x.Description).HasMaxLength(350).IsRequired();
            entity.Property(x=>x.CreatedByUserId).HasMaxLength(450).IsRequired();
            entity.HasOne(x=>x.FarmStockItem).WithMany().HasForeignKey(x=>x.FarmStockItemId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x=>x.InvoiceLine).WithMany().HasForeignKey(x=>x.InvoiceLineId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x=>x.InvoiceLineId).IsUnique().HasFilter("[InvoiceLineId] IS NOT NULL");
            entity.HasIndex(x=>new {x.BarnId,x.MovementDate});
            entity.ToTable(t=>{
                t.HasCheckConstraint("CK_FarmStockMovement_Kind","[Kind] IN ('Receipt','Issue')");
                t.HasCheckConstraint("CK_FarmStockMovement_Quantity","[Quantity] > 0");
                t.HasCheckConstraint("CK_FarmStockMovement_Cost","[UnitCost] >= 0");
            });
        });
        builder.Entity<FarmCycleExpense>(entity =>
        {
            entity.HasKey(x=>x.Id);
            entity.Property(x=>x.Category).HasMaxLength(30).IsRequired();
            entity.Property(x=>x.Notes).HasMaxLength(350);
            entity.HasOne(x=>x.ProductionCycle).WithMany().HasForeignKey(x=>x.ProductionCycleId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x=>x.InvoiceLine).WithMany().HasForeignKey(x=>x.InvoiceLineId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x=>x.InvoiceLineId).IsUnique().HasFilter("[IsDeleted] = 0");
            entity.HasIndex(x=>new {x.BarnId,x.ProductionCycleId});
        });
        builder.Entity<FarmGrowthRecord>(entity =>
        {
            entity.HasKey(x=>x.Id);
            entity.Property(x=>x.AverageWeightKg).HasPrecision(18,3);
            entity.Property(x=>x.FeedUsedKg).HasPrecision(18,3);
            entity.Property(x=>x.Notes).HasMaxLength(500);
            entity.HasOne(x=>x.ProductionCycle).WithMany().HasForeignKey(x=>x.ProductionCycleId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x=>new {x.BarnId,x.ProductionCycleId,x.RecordDate}).IsUnique().HasFilter("[IsDeleted] = 0");
            entity.ToTable(t=>{
                t.HasCheckConstraint("CK_FarmGrowth_Weight","[AverageWeightKg] > 0");
                t.HasCheckConstraint("CK_FarmGrowth_Feed","[FeedUsedKg] >= 0");
                t.HasCheckConstraint("CK_FarmGrowth_Sample","[SampleSize] > 0");
            });
        });


        builder.Entity<Invoice>(entity =>
        {
            entity.ToTable("Invoices", t =>
            {
                t.HasCheckConstraint("CK_Invoices_Type", "[Type] IN ('Sale','Purchase')");
                t.HasCheckConstraint("CK_Invoices_Status", "[Status] IN ('Draft','Posted','Cancelled')");
                t.HasCheckConstraint("CK_Invoices_Payments", "[CashPlanned] >= 0 AND [BankPlanned] >= 0");
            });
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.BarnId, x.InvoiceNumber }).IsUnique();
            entity.HasOne<MoneyAccount>().WithMany().HasForeignKey(x => x.CashMoneyAccountId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<MoneyAccount>().WithMany().HasForeignKey(x => x.BankMoneyAccountId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CashVoucher>().WithMany().HasForeignKey(x => x.CashVoucherId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CashVoucher>().WithMany().HasForeignKey(x => x.BankVoucherId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<JournalEntry>().WithMany().HasForeignKey(x => x.ReversalJournalEntryId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.CashVoucherId).IsUnique().HasFilter("[CashVoucherId] IS NOT NULL");
            entity.HasIndex(x => x.BankVoucherId).IsUnique().HasFilter("[BankVoucherId] IS NOT NULL");
            entity.HasIndex(x => x.ReversalJournalEntryId).IsUnique().HasFilter("[ReversalJournalEntryId] IS NOT NULL");

            entity.HasIndex(x => x.JournalEntryId).IsUnique().HasFilter("[JournalEntryId] IS NOT NULL");
            entity.HasOne(x => x.JournalEntry).WithMany()
                .HasForeignKey(x => x.JournalEntryId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.BarnId, x.InvoiceDate });
            entity.Property(x => x.CashPlanned).HasPrecision(18, 2);
            entity.Property(x => x.BankPlanned).HasPrecision(18, 2);
            entity.HasOne(x => x.Barn).WithMany().HasForeignKey(x => x.BarnId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Party).WithMany().HasForeignKey(x => x.PartyId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ProductionCycle>().WithMany().HasForeignKey(x => x.ProductionCycleId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<InvoiceLine>(entity =>
        {
            entity.HasOne(x => x.FarmStockItem).WithMany()
                .HasForeignKey(x => x.FarmStockItemId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.FarmStockItemId);
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.UnitPrice).HasPrecision(18, 2);
            entity.HasOne(x => x.Invoice).WithMany(x => x.Lines)
                .HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.Cascade);
            entity.ToTable(t => t.HasCheckConstraint("CK_InvoiceLines_Positive",
                "[Quantity] > 0 AND [UnitPrice] >= 0"));
        });

        builder.Entity<InvoiceChequeDraft>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Amount).HasPrecision(18, 2);
            entity.HasIndex(x => x.PostedChequeId).IsUnique().HasFilter("[PostedChequeId] IS NOT NULL");
            entity.HasOne(x => x.PostedCheque).WithMany()
                .HasForeignKey(x => x.PostedChequeId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Invoice).WithMany(x => x.ChequeDrafts)
                .HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.Cascade);
            entity.ToTable(t => t.HasCheckConstraint("CK_InvoiceChequeDrafts_Positive",
                "[Amount] > 0"));
        });

        builder.Entity<Barn>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(100);

            entity.HasIndex(x => x.Name)
                .IsUnique();

            entity.ToTable(t => t.HasCheckConstraint(
                "CK_Barns_Capacity",
                "[Capacity] > 0"));

        });

        builder.Entity<DailyMortality>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.HasOne(x => x.ProductionCycle)
                .WithMany()
                .HasForeignKey(x => x.ProductionCycleId)
                .OnDelete(DeleteBehavior.Restrict);

            // سجل واحد لكل يوم داخل الدورة
            entity.HasIndex(x => new
            {
                x.ProductionCycleId,
                x.RecordDate
            }).IsUnique();

            entity.Property(x => x.Notes)
                .HasMaxLength(1000);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_DailyMortality_DeadCount",
                    "[DeadCount] > 0");
            });
        });

        builder.Entity<ProductionCycle>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.CycleName)
                .HasMaxLength(150);

            entity.Property(x => x.Breed)
                .HasMaxLength(100);

            entity.Property(x => x.Status)
                .HasMaxLength(20);

            entity.Property(x => x.ChickPurchasePrice)
                .HasPrecision(18, 2);

            entity.HasOne(x => x.Barn)
                .WithMany(x => x.ProductionCycles)
                .HasForeignKey(x => x.BarnId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.BarnId)
                .IsUnique()
                .HasFilter("[Status] = 'Active'");

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_Cycles_Chicks",
                    "[InitialChickCount] > 0");

                t.HasCheckConstraint(
                    "CK_Cycles_Price",
                    "[ChickPurchasePrice] >= 0");
            });

        });

        builder.Entity<JournalEntry>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.HasOne(x => x.Barn)
                .WithMany()
                .HasForeignKey(x => x.BarnId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new
            {
                x.BarnId,
                x.EntryDate
            });

            entity.Property(x => x.Description)
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(x => x.ReferenceNumber)
                .HasMaxLength(100);

            entity.Property(x => x.Status)
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(x => x.RowVersion)
                .IsRowVersion();

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_JournalEntry_Status",
                    "[Status] IN ('Draft','Posted')");
            });
        });

        builder.Entity<JournalEntryLine>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.HasOne(x => x.JournalEntry)
                .WithMany(x => x.Lines)
                .HasForeignKey(x => x.JournalEntryId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.AccountingAccount)
                .WithMany()
                .HasForeignKey(x => x.AccountingAccountId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.Debit)
                .HasPrecision(18, 2);

            entity.Property(x => x.Credit)
                .HasPrecision(18, 2);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_JournalLine_Amount",
                    "([Debit] > 0 AND [Credit] = 0) OR " +
                    "([Credit] > 0 AND [Debit] = 0)");
            });
        });

        builder.Entity<BarnAssignment>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.HasIndex(x => x.BarnId)
                .IsUnique();

            entity.HasIndex(x => x.UserId)
                .IsUnique();

            entity.HasOne(x => x.Barn)
                .WithMany()
                .HasForeignKey(x => x.BarnId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.User)
                .WithMany(x => x.BarnAssignments)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

        });

        builder.Entity<AccountingAccount>(entity =>
        {
            entity.ToTable("AccountingAccounts");

            entity.HasKey(a => a.Id);

            // نفس رقم الحساب ممكن يتكرر في بركس آخر
            // لكنه لا يتكرر داخل نفس البركس
            entity.HasIndex(a => new
            {
                a.BarnId,
                a.Code
            }).IsUnique();

            entity.Property(a => a.Code)
                .HasMaxLength(12)
                .IsRequired();

            entity.Property(a => a.Name)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(a => a.AccountType)
                .HasMaxLength(20)
                .IsRequired();

            entity.HasOne(a => a.Barn)
                .WithMany()
                .HasForeignKey(a => a.BarnId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Parent)
                .WithMany(a => a.Children)
                .HasForeignKey(a => a.ParentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_AccountingAccount_Type",
                    "[AccountType] IN (" +
                    "'Asset','Liability','Equity'," +
                    "'Revenue','Cost','Expense')");
            });
        });

        builder.Entity<Party>(entity =>
        {
            entity.ToTable("Parties", table =>
            {
                table.HasCheckConstraint(
                    "CK_Parties_Role",
                    "[IsSupplier] = 1 OR [IsCustomer] = 1");

                table.HasCheckConstraint(
                    "CK_Parties_CreditLimit",
                    "[CreditLimit] >= 0");
            });

            entity.HasKey(p => p.Id);

            entity.HasOne(p => p.Barn)
                .WithMany()
                .HasForeignKey(p => p.BarnId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(p => new
            {
                p.BarnId,
                p.Name
            });

            entity.Property(p => p.Name)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(p => p.Email)
                .HasMaxLength(150);

            entity.Property(p => p.CreditLimit)
                .HasPrecision(18, 2);

            entity.Property(p => p.Notes)
                .HasMaxLength(1000);
        });

        builder.Entity<MoneyAccount>(entity =>
        {
            entity.ToTable("MoneyAccounts", table =>
            {
                table.HasCheckConstraint(
                    "CK_MoneyAccounts_Kind",
                    "[Kind] IN ('Cash', 'Bank')");
            });

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Name)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.Kind)
                .HasMaxLength(10)
                .IsRequired();

            entity.Property(x => x.BankName)
                .HasMaxLength(120);

            entity.Property(x => x.BankAccountNumber)
                .HasMaxLength(100);

            entity.HasOne(x => x.Barn)
                .WithMany()
                .HasForeignKey(x => x.BarnId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.AccountingAccount)
                .WithMany()
                .HasForeignKey(x => x.AccountingAccountId)
                .OnDelete(DeleteBehavior.Restrict);

            // لا نربط نفس الحساب المحاسبي بصندوقين
            entity.HasIndex(x => x.AccountingAccountId)
                .IsUnique();

            entity.HasIndex(x => new
            {
                x.BarnId,
                x.Kind,
                x.Name
            }).IsUnique();
        });

		builder.Entity<CashVoucher>(entity =>
		{
			entity.ToTable("CashVouchers", table =>
			{
				table.HasCheckConstraint(
					"CK_CashVouchers_Type",
					"[Type] IN ('Receipt','Payment')");

				table.HasCheckConstraint(
					"CK_CashVouchers_Status",
					"[Status] IN ('Posted','Reversed')");

				table.HasCheckConstraint(
					"CK_CashVouchers_Amount",
					"[Amount] > 0");

				table.HasCheckConstraint(
					"CK_CashVouchers_Reversal",
					"([Status] = 'Posted' AND " +
					"[ReversalJournalEntryId] IS NULL) OR " +
					"([Status] = 'Reversed' AND " +
					"[ReversalJournalEntryId] IS NOT NULL)");
			});

			entity.HasKey(x => x.Id);

			entity.Property(x => x.Amount)
				.HasPrecision(18, 2);

			entity.Property(x => x.VoucherNumber)
				.HasMaxLength(80).IsRequired();

			entity.Property(x => x.Type)
				.HasMaxLength(10).IsRequired();

			entity.Property(x => x.Description)
				.HasMaxLength(500).IsRequired();

			entity.Property(x => x.Status)
				.HasMaxLength(10).IsRequired();

			entity.Property(x => x.CreatedByUserId)
				.HasMaxLength(450).IsRequired();

			entity.HasOne(x => x.Barn)
				.WithMany()
				.HasForeignKey(x => x.BarnId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(x => x.MoneyAccount)
				.WithMany()
				.HasForeignKey(x => x.MoneyAccountId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(x => x.CounterAccountingAccount)
				.WithMany()
				.HasForeignKey(x => x.CounterAccountingAccountId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(x => x.Party)
				.WithMany()
				.HasForeignKey(x => x.PartyId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(x => x.JournalEntry)
				.WithMany()
				.HasForeignKey(x => x.JournalEntryId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(x => x.ReversalJournalEntry)
				.WithMany()
				.HasForeignKey(x => x.ReversalJournalEntryId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasIndex(x =>
				new { x.BarnId, x.VoucherNumber })
				.IsUnique();

			entity.HasIndex(x => x.IdempotencyKey)
				.IsUnique();

			entity.HasIndex(x => x.JournalEntryId)
				.IsUnique();

			entity.HasIndex(x => x.ReversalJournalEntryId)
				.IsUnique()
				.HasFilter(
					"[ReversalJournalEntryId] IS NOT NULL");

			entity.HasIndex(x =>
				new { x.BarnId, x.VoucherDate });
		});

		builder.Entity<MoneyTransfer>(entity =>
		{
			entity.ToTable("MoneyTransfers", table =>
			{
				table.HasCheckConstraint(
					"CK_MoneyTransfers_Amount",
					"[Amount] > 0");

				table.HasCheckConstraint(
					"CK_MoneyTransfers_DifferentAccounts",
					"[FromMoneyAccountId] <> [ToMoneyAccountId]");
			});

			entity.HasKey(x => x.Id);

			entity.Property(x => x.Amount)
				.HasPrecision(18, 2);

			entity.HasOne(x => x.Barn)
				.WithMany()
				.HasForeignKey(x => x.BarnId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(x => x.FromMoneyAccount)
				.WithMany()
				.HasForeignKey(x => x.FromMoneyAccountId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(x => x.ToMoneyAccount)
				.WithMany()
				.HasForeignKey(x => x.ToMoneyAccountId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(x => x.JournalEntry)
				.WithMany()
				.HasForeignKey(x => x.JournalEntryId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasIndex(x => x.JournalEntryId)
				.IsUnique();

			entity.HasIndex(x => x.IdempotencyKey)
				.IsUnique();

			entity.HasIndex(x =>
				new { x.BarnId, x.TransferDate });
		});


		builder.Entity<OpeningBalance>(entity =>
		{
			entity.ToTable("OpeningBalances", table =>
			{
				table.HasCheckConstraint(
					"CK_OpeningBalances_Amount",
					"[Amount] > 0");
			});

			entity.HasKey(x => x.Id);

			entity.Property(x => x.Amount)
				.HasPrecision(18, 2);

			entity.HasOne(x => x.Barn)
				.WithMany()
				.HasForeignKey(x => x.BarnId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(x => x.MoneyAccount)
				.WithMany()
				.HasForeignKey(x => x.MoneyAccountId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(x => x.CounterAccountingAccount)
				.WithMany()
				.HasForeignKey(x => x.CounterAccountingAccountId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(x => x.JournalEntry)
				.WithMany()
				.HasForeignKey(x => x.JournalEntryId)
				.OnDelete(DeleteBehavior.Restrict);

			// منع تسجيل رصيد افتتاحي مرتين
			// لنفس الصندوق أو الحساب البنكي
			entity.HasIndex(x => x.MoneyAccountId)
				.IsUnique();

			// كل رصيد افتتاحي له قيد مستقل
			entity.HasIndex(x => x.JournalEntryId)
				.IsUnique();
		});

		builder.Entity<Cheque>(entity =>
		{
			entity.ToTable("Cheques", table =>
			{
				table.HasCheckConstraint(
					"CK_Cheques_Amount",
					"[Amount] > 0");

				table.HasCheckConstraint(
					"CK_Cheques_Direction",
					"[Direction] IN ('Received','Issued')");

				table.HasCheckConstraint(
					"CK_Cheques_Status",
					"[Status] IN (" +
					"'Pending','Deposited','Cleared'," +
					"'Returned','Cancelled')");
			});

			entity.HasKey(x => x.Id);

			entity.Property(x => x.Amount)
				.HasPrecision(18, 2);

			entity.HasOne(x => x.Barn)
				.WithMany()
				.HasForeignKey(x => x.BarnId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(x => x.Party)
				.WithMany()
				.HasForeignKey(x => x.PartyId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(x => x.MoneyAccount)
				.WithMany()
				.HasForeignKey(x => x.MoneyAccountId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasIndex(x =>
				new { x.BarnId, x.Direction, x.Status });

			entity.HasIndex(x =>
				new { x.BarnId, x.DueDate });

			entity.HasIndex(x =>
				new { x.BarnId, x.ChequeNumber });

			entity.HasOne(c => c.LinkedCashVoucher)
				.WithMany()
				.HasForeignKey(c => c.LinkedCashVoucherId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasIndex(c => c.LinkedCashVoucherId)
				.IsUnique()
				.HasFilter("[LinkedCashVoucherId] IS NOT NULL");

			

		});

		builder.Entity<PartyOpeningBalance>(entity =>
		{
			entity.HasIndex(x => new
			{
				x.BarnId,
				x.PartyId,
				x.Direction
			})
			.IsUnique()
			.HasFilter("[IsReversed] = 0");

			entity.HasOne(x => x.Barn)
				.WithMany()
				.HasForeignKey(x => x.BarnId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(x => x.Party)
				.WithMany()
				.HasForeignKey(x => x.PartyId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(x => x.CounterAccountingAccount)
				.WithMany()
				.HasForeignKey(x => x.CounterAccountingAccountId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(x => x.JournalEntry)
				.WithMany()
				.HasForeignKey(x => x.JournalEntryId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(x => x.ReversalJournalEntry)
				.WithMany()
				.HasForeignKey(x => x.ReversalJournalEntryId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.Property(x => x.Amount)
				.HasPrecision(18, 2);
		});




	}
}
