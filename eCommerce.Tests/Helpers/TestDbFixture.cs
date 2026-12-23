using AutoMapper;
using eCommerce.Data.Data;
using eCommerce.Data.Mapper;
using eCommerce.Data.Models;
using eCommerce.Data.Services;
using eCommerce.Utilities.Enums;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;

namespace eCommerce.Tests.Helpers
{
    public sealed class TestDbFixture : IDisposable
    {
        private readonly SqliteConnection _connection;
        public ApplicationDbContext Context { get; }
        public IMapper Mapper { get; }
        public IConfiguration Configuration { get; }
        public string TempWebRoot { get; }
        public IWebHostEnvironment Environment { get; }

        public TestDbFixture()
        {
            _connection = new SqliteConnection("Filename=:memory:");
            _connection.Open();

            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlite(_connection)
                .Options;

            Context = new ApplicationDbContext(options);
            Context.Database.EnsureCreated();

            var mapperConfig = new MapperConfiguration(cfg => cfg.AddProfile<EntityDtoMapper>());
            Mapper = mapperConfig.CreateMapper();

            Configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Jwt:Key"] = "unit-test-super-secret-signing-key-at-least-32-bytes!",
                    ["Jwt:Issuer"] = "test-issuer",
                    ["Jwt:Audience"] = "test-audience",
                    ["Jwt:ExpiryMinutes"] = "60"
                })
                .Build();

            TempWebRoot = Path.Combine(Path.GetTempPath(), $"ecommerce-test-{Guid.NewGuid():N}");
            Directory.CreateDirectory(TempWebRoot);
            Environment = new StubWebHostEnvironment(TempWebRoot);
        }

        public User SeedUser(string email, string password = "Password123!", int roleId = 2)
        {
            var user = new User
            {
                FirstName = "Test",
                LastName = "User",
                Email = email.Trim().ToLowerInvariant(),
                Gender = UserGender.Male,
                Password = BCrypt.Net.BCrypt.HashPassword(password),
                UserRoleId = roleId
            };
            Context.Users.Add(user);
            Context.SaveChanges();
            return user;
        }

        public (Brand brand, Category category, Product product) SeedProduct(
            string brandName = "Acme",
            string categoryName = "Shirts",
            decimal price = 100m,
            int stock = 10,
            GenderApplicability gender = GenderApplicability.Unisex)
        {
            var brand = Context.Brands.FirstOrDefault(b => b.BrandName == brandName);
            if (brand is null)
            {
                brand = new Brand { BrandName = brandName };
                Context.Brands.Add(brand);
                Context.SaveChanges();
            }

            var category = Context.Categories.FirstOrDefault(c => c.CategoryName == categoryName && c.CategoryTargetGender == gender);
            if (category is null)
            {
                category = new Category { CategoryName = categoryName, CategoryTargetGender = gender };
                Context.Categories.Add(category);
                Context.SaveChanges();
            }

            var product = new Product
            {
                ProductName = $"{brandName} {categoryName}",
                ProductDescription = "Test description",
                BrandId = brand.BrandId,
                CategoryId = category.CategoryId,
                Price = price,
                StockQuantity = stock,
                TargetGender = gender,
                ImagePath = "images/shirts/sample.jpg",
                DateAdded = DateTime.UtcNow
            };
            Context.Products.Add(product);
            Context.SaveChanges();
            return (brand, category, product);
        }

        public UserAddress SeedAddress(int userId, bool isDefault = false)
        {
            var addr = new UserAddress
            {
                UserId = userId,
                FullName = "Test User",
                MobileNumber = "9876543210",
                City = "Mumbai",
                State = "MH",
                Pincode = "400001",
                IsDefault = isDefault
            };
            Context.UserAddresses.Add(addr);
            Context.SaveChanges();
            return addr;
        }

        public void Dispose()
        {
            Context.Dispose();
            _connection.Dispose();
            if (Directory.Exists(TempWebRoot))
            {
                Directory.Delete(TempWebRoot, recursive: true);
            }
        }
    }

    public sealed class StubWebHostEnvironment : IWebHostEnvironment
    {
        public StubWebHostEnvironment(string webRootPath)
        {
            WebRootPath = webRootPath;
            ContentRootPath = webRootPath;
            WebRootFileProvider = new PhysicalFileProvider(webRootPath);
            ContentRootFileProvider = new PhysicalFileProvider(webRootPath);
        }

        public string WebRootPath { get; set; }
        public IFileProvider WebRootFileProvider { get; set; }
        public string ApplicationName { get; set; } = "eCommerce.Tests";
        public IFileProvider ContentRootFileProvider { get; set; }
        public string ContentRootPath { get; set; }
        public string EnvironmentName { get; set; } = "Testing";
    }

    public sealed class FakePaymentService : IPaymentService
    {
        public bool ShouldVerifyCaptured { get; set; } = true;
        public string StatusToReturn { get; set; } = "captured";
        public bool ThrowOnStatus { get; set; }
        public decimal? OverridePaidAmount { get; set; }

        public Task<string> CreateOrderAsync(decimal amountInInr, string receipt)
            => Task.FromResult("order_test_123");

        public bool VerifySignature(string razorpayOrderId, string razorpayPaymentId, string razorpaySignature)
            => razorpaySignature == "valid_sig";

        public Task<string> CapturePaymentAsync(string paymentId, decimal expectedAmountInInr)
            => Task.FromResult("captured");

        public Task<string> GetPaymentStatusAsync(string paymentId)
        {
            if (ThrowOnStatus) throw new InvalidOperationException("Gateway down");
            return Task.FromResult(StatusToReturn);
        }

        public Task<PaymentVerificationResult> VerifyCapturedPaymentAsync(string paymentId, decimal expectedAmountInInr)
        {
            var paid = OverridePaidAmount ?? expectedAmountInInr;
            var ok = ShouldVerifyCaptured && paid == expectedAmountInInr;
            return Task.FromResult(new PaymentVerificationResult(ok, paid, ok ? "captured" : "failed"));
        }
    }
}
