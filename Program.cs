using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using CoffeeShop.Data;
using CoffeeShop.Helpers;
using CoffeeShop.Business.Services;

var builder = WebApplication.CreateBuilder(args);

var defaultConnectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("The DefaultConnection connection string is not configured.");
var secondaryConnectionString = builder.Configuration.GetConnectionString("SecondaryConnection");

builder.Services.AddDbContext<CoffeeShopDbContext>(options =>
    options.UseSqlServer(defaultConnectionString, sqlOptions =>
    {

        if (!string.IsNullOrWhiteSpace(secondaryConnectionString))
        {
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 5,
                maxRetryDelay: TimeSpan.FromSeconds(5),
                errorNumbersToAdd: null);
            sqlOptions.ExecutionStrategy(dependencies =>
                new SqlServerFailoverExecutionStrategy(dependencies, secondaryConnectionString));
        }
    }));
builder.Services.AddHealthChecks()
    .AddDbContextCheck<CoffeeShopDbContext>();

// 2. Cấu hình Session (dành cho Giỏ hàng)
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(60);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// 3. Cấu hình Cookie Authentication
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = "SmartAuth";
    options.DefaultChallengeScheme = "SmartAuth";
    options.DefaultSignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
})
.AddPolicyScheme("SmartAuth", "Chọn phiên khách hàng hoặc quản trị", options =>
{
    options.ForwardDefaultSelector = context =>
        context.Request.Path.StartsWithSegments("/Admin")
            ? "AdminCookie"
            : CookieAuthenticationDefaults.AuthenticationScheme;
})
.AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
{
    options.Cookie.Name = "CoffeeShop.Customer";
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
    options.SlidingExpiration = true;
    options.Events.OnRedirectToLogin = context =>
    {
        var returnUrl = context.Request.PathBase + context.Request.Path + context.Request.QueryString;
        context.Response.Redirect("/Account/Login?returnUrl=" + Uri.EscapeDataString(returnUrl));
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.Redirect("/Account/AccessDenied");
        return Task.CompletedTask;
    };
    options.Events.OnValidatePrincipal = async context =>
    {
        var principal = context.Principal;
        if (principal?.Identity?.IsAuthenticated != true)
        {
            return;
        }

        var isCustomerPrincipal = principal.IsInRole("Customer") || principal.HasClaim(c => c.Type == "CustomerId");
        if (!isCustomerPrincipal)
        {
            return;
        }

        var db = context.HttpContext.RequestServices.GetRequiredService<CoffeeShopDbContext>();
        var customerIdClaim = principal.FindFirstValue("CustomerId");
        var username = principal.Identity?.Name;

        CoffeeShop.Data.Entities.Customer? customer = null;
        if (int.TryParse(customerIdClaim, out var customerId) && customerId > 0)
        {
            customer = await db.Customers.AsNoTracking()
                .FirstOrDefaultAsync(item => item.MaKH == customerId, context.HttpContext.RequestAborted);
        }
        else if (!string.IsNullOrWhiteSpace(username))
        {
            customer = await db.Customers.AsNoTracking()
                .FirstOrDefaultAsync(item => item.TaiKhoan == username, context.HttpContext.RequestAborted);
        }

        var accountLocked = false;
        if (customer != null && !string.IsNullOrWhiteSpace(customer.TaiKhoan))
        {
            accountLocked = await db.Accounts.AsNoTracking()
                .AnyAsync(item => item.TenDangNhap == customer.TaiKhoan && !item.TrangThai, context.HttpContext.RequestAborted);
        }

        if (customer == null || !customer.TrangThai || accountLocked)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            context.HttpContext.Items["LockedCustomerSignOut"] = true;
        }
    };
})
.AddCookie("AdminCookie", options =>
{
    options.Cookie.Name = "CoffeeShop.Admin";
    options.LoginPath = "/Admin/Account/Login";
    options.LogoutPath = "/Admin/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
    options.SlidingExpiration = true;
    options.Events.OnRedirectToLogin = context =>
    {
        var returnUrl = context.Request.PathBase + context.Request.Path + context.Request.QueryString;
        context.Response.Redirect("/Admin/Account/Login?returnUrl=" + Uri.EscapeDataString(returnUrl));
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.Redirect("/Account/AccessDenied");
        return Task.CompletedTask;
    };
    options.Events.OnValidatePrincipal = async context =>
    {
        var principal = context.Principal;
        if (principal?.Identity?.IsAuthenticated != true)
        {
            return;
        }

        var isCustomerPrincipal = principal.IsInRole("Customer") || principal.HasClaim(c => c.Type == "CustomerId");
        if (!isCustomerPrincipal)
        {
            return;
        }

        var db = context.HttpContext.RequestServices.GetRequiredService<CoffeeShopDbContext>();
        var customerIdClaim = principal.FindFirstValue("CustomerId");
        var username = principal.Identity?.Name;

        CoffeeShop.Data.Entities.Customer? customer = null;
        if (int.TryParse(customerIdClaim, out var customerId) && customerId > 0)
        {
            customer = await db.Customers.AsNoTracking()
                .FirstOrDefaultAsync(item => item.MaKH == customerId, context.HttpContext.RequestAborted);
        }
        else if (!string.IsNullOrWhiteSpace(username))
        {
            customer = await db.Customers.AsNoTracking()
                .FirstOrDefaultAsync(item => item.TaiKhoan == username, context.HttpContext.RequestAborted);
        }

        var accountLocked = false;
        if (customer != null && !string.IsNullOrWhiteSpace(customer.TaiKhoan))
        {
            accountLocked = await db.Accounts.AsNoTracking()
                .AnyAsync(item => item.TenDangNhap == customer.TaiKhoan && !item.TrangThai, context.HttpContext.RequestAborted);
        }

        if (customer == null || !customer.TrangThai || accountLocked)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            context.HttpContext.Items["LockedCustomerSignOut"] = true;
        }
    };
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddMemoryCache();
builder.Services.AddScoped<PersistentCartStore>();
builder.Services.AddScoped<OrderManagementService>();
builder.Services.AddScoped<StaffMemberResolver>();
builder.Services.AddScoped<PromotionPricingService>();
builder.Services.AddSingleton<CoffeeShop.Controllers.Api.ApiSessionStore>();
builder.Services.AddScoped<CoffeeShop.Controllers.Api.ApiSessionAuthorizationFilter>();
builder.Services.AddControllersWithViews()
    .AddRazorOptions(options =>
    {
        options.ViewLocationFormats.Insert(0, "/Presentation/Views/{1}/{0}.cshtml");
        options.ViewLocationFormats.Insert(1, "/Presentation/Views/Shared/{0}.cshtml");
        options.AreaViewLocationFormats.Insert(0, "/Presentation/Areas/{2}/Views/{1}/{0}.cshtml");
        options.AreaViewLocationFormats.Insert(1, "/Presentation/Areas/{2}/Views/Shared/{0}.cshtml");
    });

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseWhen(context => !context.Request.Path.StartsWithSegments("/api"), appBuilder =>
{
    appBuilder.UseHttpsRedirection();
});
app.UseStaticFiles();

app.UseRouting();

app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

// Route cho Area (Admin)
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

// Default Route (Storefront)
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Tự động đồng bộ schema Khuyến mãi & Voucher nếu CSDL chưa chạy script thủ công
using (var scope = app.Services.CreateScope())
{
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<CoffeeShopDbContext>();
        await db.Database.ExecuteSqlRawAsync(@"
            IF OBJECT_ID(N'[dbo].[ChuongTrinhKhuyenMai]', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[ChuongTrinhKhuyenMai](
                    [MaCTKM] [int] IDENTITY(1,1) NOT NULL,
                    [TenCTKM] [nvarchar](150) NOT NULL,
                    [MoTa] [nvarchar](500) NULL,
                    [NgayBatDau] [datetime2](7) NULL,
                    [NgayKetThuc] [datetime2](7) NULL,
                    [Status] [nvarchar](20) NOT NULL CONSTRAINT [DF_ChuongTrinhKhuyenMai_Status] DEFAULT (N'active'),
                    [DiscountType] [nvarchar](30) NOT NULL CONSTRAINT [DF_ChuongTrinhKhuyenMai_DiscountType] DEFAULT (N'percent'),
                    [DiscountValue] [decimal](12, 2) NOT NULL CONSTRAINT [DF_ChuongTrinhKhuyenMai_DiscountValue] DEFAULT (0),
                    [MaxDiscountAmount] [decimal](12, 2) NULL,
                    [MinOrderAmount] [decimal](12, 2) NOT NULL CONSTRAINT [DF_ChuongTrinhKhuyenMai_MinOrderAmount] DEFAULT (0),
                    [TrangThai] [bit] NOT NULL CONSTRAINT [DF_ChuongTrinhKhuyenMai_TrangThai] DEFAULT (1),
                    CONSTRAINT [PK_ChuongTrinhKhuyenMai] PRIMARY KEY CLUSTERED ([MaCTKM] ASC)
                );
            END;

            IF COL_LENGTH(N'dbo.ChuongTrinhKhuyenMai', N'Status') IS NULL
                ALTER TABLE [dbo].[ChuongTrinhKhuyenMai] ADD [Status] [nvarchar](20) NOT NULL CONSTRAINT [DF_ChuongTrinhKhuyenMai_Status] DEFAULT (N'active');
            IF COL_LENGTH(N'dbo.ChuongTrinhKhuyenMai', N'DiscountType') IS NULL
                ALTER TABLE [dbo].[ChuongTrinhKhuyenMai] ADD [DiscountType] [nvarchar](30) NOT NULL CONSTRAINT [DF_ChuongTrinhKhuyenMai_DiscountType] DEFAULT (N'percent');
            IF COL_LENGTH(N'dbo.ChuongTrinhKhuyenMai', N'DiscountValue') IS NULL
                ALTER TABLE [dbo].[ChuongTrinhKhuyenMai] ADD [DiscountValue] [decimal](12, 2) NOT NULL CONSTRAINT [DF_ChuongTrinhKhuyenMai_DiscountValue] DEFAULT (0);
            IF COL_LENGTH(N'dbo.ChuongTrinhKhuyenMai', N'MaxDiscountAmount') IS NULL
                ALTER TABLE [dbo].[ChuongTrinhKhuyenMai] ADD [MaxDiscountAmount] [decimal](12, 2) NULL;
            IF COL_LENGTH(N'dbo.ChuongTrinhKhuyenMai', N'MinOrderAmount') IS NULL
                ALTER TABLE [dbo].[ChuongTrinhKhuyenMai] ADD [MinOrderAmount] [decimal](12, 2) NOT NULL CONSTRAINT [DF_ChuongTrinhKhuyenMai_MinOrderAmount] DEFAULT (0);
            IF COL_LENGTH(N'dbo.ChuongTrinhKhuyenMai', N'OrderDiscountValue') IS NULL
                ALTER TABLE [dbo].[ChuongTrinhKhuyenMai] ADD [OrderDiscountValue] [decimal](12, 2) NULL;
            IF COL_LENGTH(N'dbo.ChuongTrinhKhuyenMai', N'OrderMinOrderAmount') IS NULL
                ALTER TABLE [dbo].[ChuongTrinhKhuyenMai] ADD [OrderMinOrderAmount] [decimal](12, 2) NULL;

            EXEC(N'
                UPDATE [dbo].[ChuongTrinhKhuyenMai]
                SET [OrderDiscountValue] = [DiscountValue],
                    [OrderMinOrderAmount] = [MinOrderAmount],
                    [DiscountType] = N''percent'',
                    [DiscountValue] = 0,
                    [MinOrderAmount] = 0
                WHERE [DiscountType] = N''order_threshold''
                  AND [OrderDiscountValue] IS NULL;
            ');

            IF OBJECT_ID(N'[dbo].[ChuongTrinhKhuyenMaiMucHoaDon]', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[ChuongTrinhKhuyenMaiMucHoaDon](
                    [MaMucGiamHD] [int] IDENTITY(1,1) NOT NULL,
                    [MaCTKM] [int] NOT NULL,
                    [MinOrderAmount] [decimal](12, 2) NOT NULL,
                    [DiscountAmount] [decimal](12, 2) NOT NULL,
                    CONSTRAINT [PK_ChuongTrinhKhuyenMaiMucHoaDon] PRIMARY KEY CLUSTERED ([MaMucGiamHD] ASC),
                    CONSTRAINT [FK_ChuongTrinhKhuyenMaiMucHoaDon_ChuongTrinhKhuyenMai] FOREIGN KEY([MaCTKM]) REFERENCES [dbo].[ChuongTrinhKhuyenMai]([MaCTKM]) ON DELETE CASCADE
                );
            END;
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ChuongTrinhKhuyenMaiMucHoaDon_MaCTKM_MinOrderAmount' AND object_id = OBJECT_ID(N'[dbo].[ChuongTrinhKhuyenMaiMucHoaDon]'))
                CREATE UNIQUE INDEX [IX_ChuongTrinhKhuyenMaiMucHoaDon_MaCTKM_MinOrderAmount] ON [dbo].[ChuongTrinhKhuyenMaiMucHoaDon]([MaCTKM], [MinOrderAmount]);

            INSERT INTO [dbo].[ChuongTrinhKhuyenMaiMucHoaDon] ([MaCTKM], [MinOrderAmount], [DiscountAmount])
            SELECT program.[MaCTKM],
                   COALESCE(program.[OrderMinOrderAmount], program.[MinOrderAmount]),
                   COALESCE(program.[OrderDiscountValue], program.[DiscountValue])
            FROM [dbo].[ChuongTrinhKhuyenMai] AS program
            WHERE COALESCE(program.[OrderDiscountValue],
                    CASE WHEN program.[DiscountType] = N'order_threshold' THEN program.[DiscountValue] END) > 0
              AND COALESCE(program.[OrderMinOrderAmount],
                    CASE WHEN program.[DiscountType] = N'order_threshold' THEN program.[MinOrderAmount] END) > 0
              AND NOT EXISTS (
                  SELECT 1
                  FROM [dbo].[ChuongTrinhKhuyenMaiMucHoaDon] AS tier
                  WHERE tier.[MaCTKM] = program.[MaCTKM]
                    AND tier.[MinOrderAmount] = COALESCE(program.[OrderMinOrderAmount], program.[MinOrderAmount])
                    AND tier.[DiscountAmount] = COALESCE(program.[OrderDiscountValue], program.[DiscountValue])
              );

            UPDATE program
            SET [OrderDiscountValue] = NULL,
                [OrderMinOrderAmount] = NULL
            FROM [dbo].[ChuongTrinhKhuyenMai] AS program
            WHERE EXISTS (
                SELECT 1
                FROM [dbo].[ChuongTrinhKhuyenMaiMucHoaDon] AS tier
                WHERE tier.[MaCTKM] = program.[MaCTKM]
                  AND tier.[MinOrderAmount] = COALESCE(program.[OrderMinOrderAmount], program.[MinOrderAmount])
            );

            IF COL_LENGTH(N'dbo.Voucher', N'MaCTKM') IS NULL
                ALTER TABLE [dbo].[Voucher] ADD [MaCTKM] [int] NULL;
            IF COL_LENGTH(N'dbo.Voucher', N'LoaiGiamGia') IS NULL
            BEGIN
                ALTER TABLE [dbo].[Voucher] ADD [LoaiGiamGia] [int] NOT NULL CONSTRAINT [DF_Voucher_LoaiGiamGia] DEFAULT (1);
                EXEC(N'UPDATE [dbo].[Voucher] SET [LoaiGiamGia] = CASE WHEN UPPER(ISNULL([PhanLoaiGiam], ''PERCENT'')) = ''AMOUNT'' THEN 2 ELSE 1 END');
            END;
            IF COL_LENGTH(N'dbo.Voucher', N'UsageType') IS NULL
            BEGIN
                ALTER TABLE [dbo].[Voucher] ADD [UsageType] [nvarchar](10) NOT NULL CONSTRAINT [DF_Voucher_UsageType] DEFAULT (N'multi');
                EXEC(N'UPDATE [dbo].[Voucher] SET [UsageType] = CASE WHEN [SoLuongToiDa] = 1 THEN N''single'' ELSE N''multi'' END');
            END;
            IF COL_LENGTH(N'dbo.Voucher', N'IsRedeemableByPoints') IS NULL
                ALTER TABLE [dbo].[Voucher] ADD [IsRedeemableByPoints] [bit] NOT NULL CONSTRAINT [DF_Voucher_IsRedeemableByPoints] DEFAULT (0);
            IF COL_LENGTH(N'dbo.Voucher', N'PointsCost') IS NULL
                ALTER TABLE [dbo].[Voucher] ADD [PointsCost] [int] NOT NULL CONSTRAINT [DF_Voucher_PointsCost] DEFAULT (0);

            IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Voucher_ChuongTrinhKhuyenMai')
                EXEC(N'ALTER TABLE [dbo].[Voucher] WITH CHECK ADD CONSTRAINT [FK_Voucher_ChuongTrinhKhuyenMai] FOREIGN KEY([MaCTKM]) REFERENCES [dbo].[ChuongTrinhKhuyenMai]([MaCTKM]) ON DELETE SET NULL');

            IF OBJECT_ID(N'[dbo].[KhuyenMaiSanPham]', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[KhuyenMaiSanPham](
                    [MaKMSP] [int] IDENTITY(1,1) NOT NULL,
                    [MaCTKM] [int] NULL,
                    [MaVoucher] [int] NULL,
                    [MaSP] [int] NOT NULL,
                    [LoaiGiamGia] [int] NOT NULL CONSTRAINT [DF_KhuyenMaiSanPham_LoaiGiamGia] DEFAULT (1),
                    [GiaTriGiam] [decimal](12, 2) NOT NULL CONSTRAINT [DF_KhuyenMaiSanPham_GiaTriGiam] DEFAULT (0),
                    [ShowOnStorefront] [bit] NOT NULL CONSTRAINT [DF_KhuyenMaiSanPham_ShowOnStorefront] DEFAULT (1),
                    [SortOrder] [int] NOT NULL CONSTRAINT [DF_KhuyenMaiSanPham_SortOrder] DEFAULT (0),
                    [TrangThai] [bit] NOT NULL CONSTRAINT [DF_KhuyenMaiSanPham_TrangThai] DEFAULT (1),
                    CONSTRAINT [PK_KhuyenMaiSanPham] PRIMARY KEY CLUSTERED ([MaKMSP] ASC),
                    CONSTRAINT [FK_KhuyenMaiSanPham_ChuongTrinhKhuyenMai] FOREIGN KEY([MaCTKM]) REFERENCES [dbo].[ChuongTrinhKhuyenMai]([MaCTKM]) ON DELETE SET NULL,
                    CONSTRAINT [FK_KhuyenMaiSanPham_Voucher] FOREIGN KEY([MaVoucher]) REFERENCES [dbo].[Voucher]([MaVoucher]) ON DELETE SET NULL,
                    CONSTRAINT [FK_KhuyenMaiSanPham_SanPham] FOREIGN KEY([MaSP]) REFERENCES [dbo].[SanPham]([MaSP]) ON DELETE CASCADE
                );
            END;
            IF COL_LENGTH(N'dbo.KhuyenMaiSanPham', N'ShowOnStorefront') IS NULL
                ALTER TABLE [dbo].[KhuyenMaiSanPham] ADD [ShowOnStorefront] [bit] NOT NULL CONSTRAINT [DF_KhuyenMaiSanPham_ShowOnStorefront] DEFAULT (1);
            IF COL_LENGTH(N'dbo.KhuyenMaiSanPham', N'SortOrder') IS NULL
                ALTER TABLE [dbo].[KhuyenMaiSanPham] ADD [SortOrder] [int] NOT NULL CONSTRAINT [DF_KhuyenMaiSanPham_SortOrder] DEFAULT (0);

            IF COL_LENGTH(N'dbo.HoaDon', N'MaCTKM') IS NULL
                ALTER TABLE [dbo].[HoaDon] ADD [MaCTKM] [int] NULL;

            DECLARE @LegacyPromotionForeignKey sysname;
            SELECT TOP (1) @LegacyPromotionForeignKey = fk.name
            FROM sys.foreign_keys AS fk
            INNER JOIN sys.foreign_key_columns AS fkc ON fkc.constraint_object_id = fk.object_id
            WHERE fk.parent_object_id = OBJECT_ID(N'[dbo].[HoaDon]')
              AND COL_NAME(fkc.parent_object_id, fkc.parent_column_id) = N'MaCTKM'
              AND OBJECT_NAME(fkc.referenced_object_id) IN (N'chitietkm', N'ChiTietKM');
            IF @LegacyPromotionForeignKey IS NOT NULL
            BEGIN
                DECLARE @DropLegacyPromotionForeignKeySql nvarchar(500) =
                    N'ALTER TABLE [dbo].[HoaDon] DROP CONSTRAINT ' + QUOTENAME(@LegacyPromotionForeignKey);
                EXEC sys.sp_executesql @DropLegacyPromotionForeignKeySql;
            END;

            IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_HoaDon_ChuongTrinhKhuyenMai')
                EXEC(N'ALTER TABLE [dbo].[HoaDon] WITH CHECK ADD CONSTRAINT [FK_HoaDon_ChuongTrinhKhuyenMai] FOREIGN KEY([MaCTKM]) REFERENCES [dbo].[ChuongTrinhKhuyenMai]([MaCTKM])');

            IF COL_LENGTH(N'dbo.ChiTietHoaDon', N'OriginalPrice') IS NULL
                ALTER TABLE [dbo].[ChiTietHoaDon] ADD [OriginalPrice] [decimal](12, 2) NOT NULL CONSTRAINT [DF_ChiTietHoaDon_OriginalPrice] DEFAULT (0);
            IF COL_LENGTH(N'dbo.ChiTietHoaDon', N'DiscountAmount') IS NULL
                ALTER TABLE [dbo].[ChiTietHoaDon] ADD [DiscountAmount] [decimal](12, 2) NOT NULL CONSTRAINT [DF_ChiTietHoaDon_DiscountAmount] DEFAULT (0);
            IF COL_LENGTH(N'dbo.ChiTietHoaDon', N'FinalPrice') IS NULL
                ALTER TABLE [dbo].[ChiTietHoaDon] ADD [FinalPrice] [decimal](12, 2) NOT NULL CONSTRAINT [DF_ChiTietHoaDon_FinalPrice] DEFAULT (0);
            IF COL_LENGTH(N'dbo.ChiTietHoaDon', N'PromotionId') IS NULL
                ALTER TABLE [dbo].[ChiTietHoaDon] ADD [PromotionId] [int] NULL;
            IF COL_LENGTH(N'dbo.ChiTietHoaDon', N'VoucherId') IS NULL
                ALTER TABLE [dbo].[ChiTietHoaDon] ADD [VoucherId] [int] NULL;

            IF COL_LENGTH(N'dbo.Voucher', N'AudienceType') IS NULL
                ALTER TABLE [dbo].[Voucher] ADD [AudienceType] [nvarchar](10) NOT NULL CONSTRAINT [DF_Voucher_AudienceType] DEFAULT (N'all');
            IF COL_LENGTH(N'dbo.Voucher', N'AudienceTier') IS NULL
                ALTER TABLE [dbo].[Voucher] ADD [AudienceTier] [nvarchar](20) NULL;
            IF OBJECT_ID(N'dbo.VoucherCustomer', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[VoucherCustomer](
                    [MaVoucher] [int] NOT NULL,
                    [MaKH] [int] NOT NULL,
                    [IsUsed] [bit] NOT NULL CONSTRAINT [DF_VoucherCustomer_IsUsed] DEFAULT (0),
                    [UsedAt] [datetime2](7) NULL,
                    CONSTRAINT [PK_VoucherCustomer] PRIMARY KEY ([MaVoucher], [MaKH]),
                    CONSTRAINT [FK_VoucherCustomer_Voucher] FOREIGN KEY ([MaVoucher]) REFERENCES [dbo].[Voucher]([MaVoucher]) ON DELETE CASCADE,
                    CONSTRAINT [FK_VoucherCustomer_KhachHang] FOREIGN KEY ([MaKH]) REFERENCES [dbo].[KhachHang]([MaKH])
                );
            END;
            IF OBJECT_ID(N'dbo.LichSuTrangThaiHoaDon', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[LichSuTrangThaiHoaDon](
                    [MaLichSu] [int] IDENTITY(1,1) NOT NULL,
                    [MaHD] [int] NOT NULL,
                    [TrangThai] [nvarchar](50) NOT NULL,
                    [ThoiGian] [datetime2](7) NOT NULL,
                    [NguoiXuLy] [nvarchar](100) NULL,
                    CONSTRAINT [PK_LichSuTrangThaiHoaDon] PRIMARY KEY ([MaLichSu]),
                    CONSTRAINT [FK_LichSuTrangThaiHoaDon_HoaDon_MaHD] FOREIGN KEY ([MaHD]) REFERENCES [dbo].[HoaDon]([MaHD]) ON DELETE CASCADE
                );
            END;
        ");
    }
    catch (Exception exception)
    {
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        logger.LogError(exception, "Failed to synchronize the promotion and voucher database schema.");
    }
}

app.MapHealthChecks("/health");

app.Run();
