using e_Commerce.API.Controllers;
using e_Commerce.API.Extensions;
using eCommerce.Data.DTOs;
using eCommerce.Data.Repository.Implementation;
using eCommerce.Data.Services;
using eCommerce.Tests.Helpers;
using eCommerce.Utilities;
using eCommerce.Utilities.Enums;
using eCommerce.Utilities.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Xunit;

namespace eCommerce.Tests
{
    public class UtilitiesAndPaymentTests
    {
        [Theory]
        [InlineData("male", GenderApplicability.Male)]
        [InlineData("FEMALE", GenderApplicability.Female)]
        [InlineData(" Unisex ", GenderApplicability.Unisex)]
        public void GenderConverter_ParsesCaseInsensitively(string input, GenderApplicability expected)
        {
            Assert.Equal(expected, GenderConverter.GetTargetGender(input));
        }

        [Fact]
        public void GenderConverter_HandlesNullAndInvalidValues()
        {
            Assert.Equal(string.Empty, GenderConverter.GetTargetGenderString(null));
            Assert.Equal(string.Empty, GenderConverter.GetUserGenderString(null));
            Assert.Throws<BadRequestException>(() => GenderConverter.GetTargetGender("unknown"));
            Assert.Throws<BadRequestException>(() => GenderConverter.GetUserGender("99"));
        }

        [Fact]
        public void OrderStatusHelper_EnforcesValidTransitions()
        {
            Assert.True(OrderStatusHelper.CanTransition(OrderStatus.Pending, OrderStatus.Shipped));
            Assert.True(OrderStatusHelper.CanTransition(OrderStatus.Shipped, OrderStatus.Delivered));
            Assert.False(OrderStatusHelper.CanTransition(OrderStatus.Delivered, OrderStatus.Pending));
            Assert.False(OrderStatusHelper.CanTransition(OrderStatus.Cancelled, OrderStatus.Shipped));
            Assert.Throws<BadRequestException>(() => OrderStatusHelper.Parse("MadeUp"));
        }

        [Fact]
        public void RazorpayPaymentService_VerifySignature_WorksTimingSafely()
        {
            var settings = Options.Create(new PaymentSettings
            {
                KeyId = "rzp_test_id",
                KeySecret = "super_secret_value"
            });
            var svc = new RazorpayPaymentService(settings, NullLogger<RazorpayPaymentService>.Instance);

            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes("super_secret_value"));
            var validSig = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes("order_1|pay_1"))).ToLowerInvariant();

            Assert.True(svc.VerifySignature("order_1", "pay_1", validSig));
            Assert.False(svc.VerifySignature("order_1", "pay_1", "tampered_sig"));
            Assert.False(svc.VerifySignature("order_1", "pay_2", validSig));
        }

        [Fact]
        public void ConfirmPaymentPayload_DeserializesFromJson()
        {
            var json = """{"razorpayOrderId":"order_1","razorpayPaymentId":"pay_1","razorpaySignature":"sig_1"}""";
            var payload = JsonSerializer.Deserialize<ConfirmPaymentPayload>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            Assert.NotNull(payload);
            Assert.Equal("order_1", payload.RazorpayOrderId);
            Assert.Equal("pay_1", payload.RazorpayPaymentId);
            Assert.Equal("sig_1", payload.RazorpaySignature);
        }

        [Fact]
        public void ClaimsPrincipalExtensions_EnforceOwnershipAndAdmin()
        {
            var user = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim("userid", "7"), new Claim(ClaimTypes.Role, "User")], "Test"));
            var admin = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim("userid", "1"), new Claim(ClaimTypes.Role, "Admin")], "Test"));

            user.EnsureOwnerOrAdmin(7);
            Assert.Throws<ForbiddenException>(() => user.EnsureOwnerOrAdmin(8));
            admin.EnsureOwnerOrAdmin(8);
        }

        [Fact]
        public async Task PaymentController_Initialize_ReturnsOrderDetailsAndPublicKeyId()
        {
            using var fx = new TestDbFixture();
            var user = fx.SeedUser("payer@example.com");
            var (_, _, product) = fx.SeedProduct(price: 199.50m, stock: 5);
            var cartRepo = new UserCartRepository(fx.Mapper, fx.Context);
            await cartRepo.AddProductInCart(user.UserId, new AddUserCartDTO { ProductId = product.ProductId });

            var controller = new PaymentController(
                new FakePaymentService(),
                cartRepo,
                Options.Create(new PaymentSettings
                {
                    KeyId = "rzp_test_public_id",
                    KeySecret = "super_secret_do_not_expose"
                }))
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext
                    {
                        User = new ClaimsPrincipal(new ClaimsIdentity(
                            [new Claim("userid", user.UserId.ToString()), new Claim(ClaimTypes.Role, "User")], "Test"))
                    }
                }
            };

            var result = await controller.Initialize();
            var ok = Assert.IsType<OkObjectResult>(result);
            var json = JsonSerializer.Serialize(ok.Value);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            Assert.Equal("order_test_123", root.GetProperty("orderId").GetString());
            Assert.Equal(199.50m, root.GetProperty("amount").GetDecimal());
            Assert.Equal("INR", root.GetProperty("currency").GetString());
            Assert.Equal("rzp_test_public_id", root.GetProperty("keyId").GetString());
            Assert.DoesNotContain("super_secret_do_not_expose", json);
        }
    }

    public class AccountRepositoryTests
    {
        [Fact]
        public async Task Register_AlwaysAssignsUserRole_AndNormalizesEmailForLogin()
        {
            using var fx = new TestDbFixture();
            var repo = new AccountRepository(fx.Context, fx.Configuration);

            await repo.Register(new RegisterDTO
            {
                FirstName = "First",
                LastName = "Signup",
                Gender = "male",
                Email = "FIRST@Example.COM",
                Password = "Password123!",
                ConfirmPassword = "Password123!"
            });

            var saved = await fx.Context.Users.Include(u => u.UserRole).SingleAsync();
            Assert.Equal("User", saved.UserRole.RoleName);
            Assert.Equal("first@example.com", saved.Email);

            var token = await repo.Login(new LoginDTO { Email = "First@Example.com", Password = "Password123!" });
            Assert.False(string.IsNullOrWhiteSpace(token));
            Assert.Null(await repo.Login(new LoginDTO { Email = "First@Example.com", Password = "WrongPassword" }));
        }

        [Fact]
        public async Task EditUserInformation_AllowsKeepingOwnEmail_RejectsOtherUsersEmail()
        {
            using var fx = new TestDbFixture();
            var u1 = fx.SeedUser("one@example.com");
            fx.SeedUser("two@example.com");
            var repo = new AccountRepository(fx.Context, fx.Configuration);

            var updated = await repo.EditUserInformation(u1.UserId, new UpdateUserDTO { Email = "ONE@example.com", FirstName = "Updated" });
            Assert.True(updated);

            await Assert.ThrowsAsync<ConflictException>(() =>
                repo.EditUserInformation(u1.UserId, new UpdateUserDTO { Email = "two@example.com" }));
        }
    }

    public class ProfileCartOrderRepositoryTests
    {
        [Fact]
        public async Task SetDefaultAddress_OnlyChangesTargetUsersAddresses()
        {
            using var fx = new TestDbFixture();
            var userA = fx.SeedUser("a@example.com");
            var userB = fx.SeedUser("b@example.com");
            var aDefault = fx.SeedAddress(userA.UserId, isDefault: true);
            var bFirst = fx.SeedAddress(userB.UserId, isDefault: false);

            var repo = new UserProfileRepository(fx.Context, fx.Mapper);
            await repo.SetDefaultAddress(userB.UserId, bFirst.UserAddressId);

            Assert.True((await fx.Context.UserAddresses.AsNoTracking().FirstAsync(a => a.UserAddressId == aDefault.UserAddressId)).IsDefault);
            Assert.True((await fx.Context.UserAddresses.AsNoTracking().FirstAsync(a => a.UserAddressId == bFirst.UserAddressId)).IsDefault);
        }

        [Fact]
        public async Task UpdateUserAddress_PreservesIsDefault_WhenOmitted()
        {
            using var fx = new TestDbFixture();
            var user = fx.SeedUser("a@example.com");
            var addr = fx.SeedAddress(user.UserId, isDefault: true);
            var repo = new UserProfileRepository(fx.Context, fx.Mapper);

            await repo.UpdateUserAddress(user.UserId, addr.UserAddressId, new UpdateUserAddressDTO { City = "Delhi" });

            var reloaded = await fx.Context.UserAddresses.AsNoTracking().FirstAsync(a => a.UserAddressId == addr.UserAddressId);
            Assert.Equal("Delhi", reloaded.City);
            Assert.True(reloaded.IsDefault);
        }

        [Fact]
        public async Task ProfileAndCart_EnforceOwnership_AndIgnoreBodyUserId()
        {
            using var fx = new TestDbFixture();
            var userA = fx.SeedUser("a@example.com");
            var userB = fx.SeedUser("b@example.com");
            var (_, _, product) = fx.SeedProduct(stock: 5);

            var profileRepo = new UserProfileRepository(fx.Context, fx.Mapper);
            var cartRepo = new UserCartRepository(fx.Mapper, fx.Context);

            await profileRepo.AddToWishlist(userA.UserId, new AddUserWishlistDTO { ProductId = product.ProductId, UserId = userB.UserId });
            await cartRepo.AddProductInCart(userA.UserId, new AddUserCartDTO { ProductId = product.ProductId, UserId = userB.UserId });

            var wishlist = await profileRepo.GetUserAllWishlistProducts(userA.UserId);
            Assert.Single(wishlist);
            Assert.Empty(await profileRepo.GetUserAllWishlistProducts(userB.UserId));
            await Assert.ThrowsAsync<ForbiddenException>(() => profileRepo.DeleteWishlistItem(userB.UserId, wishlist[0].UserWishlistId));
            await Assert.ThrowsAsync<NotFoundException>(() => profileRepo.DeleteWishlistItem(userA.UserId, 9999));

            var cart = await cartRepo.GetUserCartProducts(userA.UserId);
            Assert.Single(cart);
            Assert.Empty(await cartRepo.GetUserCartProducts(userB.UserId));
            await Assert.ThrowsAsync<ForbiddenException>(() => cartRepo.UpdateProductQuantityInCart(userB.UserId, cart[0].UserCartId, new UpdateUserCartDTO { Quantity = 2 }));
            await Assert.ThrowsAsync<BadRequestException>(() => cartRepo.UpdateProductQuantityInCart(userA.UserId, cart[0].UserCartId, new UpdateUserCartDTO { Quantity = -1 }));
            await Assert.ThrowsAsync<BadRequestException>(() => cartRepo.UpdateProductQuantityInCart(userA.UserId, cart[0].UserCartId, new UpdateUserCartDTO { Quantity = 6 }));
        }

        [Fact]
        public async Task RemoveCart_CommitsDeletionsInsideTransaction()
        {
            using var fx = new TestDbFixture();
            var user = fx.SeedUser("cart@example.com");
            var (_, _, product) = fx.SeedProduct(stock: 10);
            var cartRepo = new UserCartRepository(fx.Mapper, fx.Context);

            await cartRepo.AddProductInCart(user.UserId, new AddUserCartDTO { ProductId = product.ProductId });
            await cartRepo.RemoveCart(user.UserId);

            Assert.Equal(0, await cartRepo.GetUserCartCount(user.UserId));
        }

        [Fact]
        public async Task AddUserOrderAsync_CreatesOrderItems_UpdatesStockAndTimesBought_ClearsCart()
        {
            using var fx = new TestDbFixture();
            var user = fx.SeedUser("buyer@example.com");
            var addr = fx.SeedAddress(user.UserId, isDefault: true);
            var (_, _, product) = fx.SeedProduct(price: 250.50m, stock: 5);

            var cartRepo = new UserCartRepository(fx.Mapper, fx.Context);
            await cartRepo.AddProductInCart(user.UserId, new AddUserCartDTO { ProductId = product.ProductId });
            await cartRepo.AddProductInCart(user.UserId, new AddUserCartDTO { ProductId = product.ProductId });

            var payment = new FakePaymentService();
            var orderRepo = new UserOrderRepository(fx.Context, fx.Mapper, payment, NullLogger<UserOrderRepository>.Instance);

            var order = await orderRepo.AddUserOrderAsync(user.UserId, new AddUserOrderDTO
            {
                PaymentId = "pay_ok_1",
                UserAddressId = addr.UserAddressId
            });

            Assert.Equal(501.00m, order.TotalAmount);
            Assert.Single(order.OrderItems);
            Assert.Equal(2, order.OrderItems[0].Quantity);
            Assert.Equal(0, await cartRepo.GetUserCartCount(user.UserId));

            var updatedProduct = await fx.Context.Products.AsNoTracking().FirstAsync(p => p.ProductId == product.ProductId);
            Assert.Equal(3, updatedProduct.StockQuantity);
            Assert.Equal(2, updatedProduct.TimesBought);

            // Replay prevention
            await Assert.ThrowsAsync<ConflictException>(() =>
                orderRepo.AddUserOrderAsync(user.UserId, new AddUserOrderDTO { PaymentId = "pay_ok_1", UserAddressId = addr.UserAddressId }));

            // Payment status outage does not crash admin order list
            payment.ThrowOnStatus = true;
            var adminOrders = await orderRepo.GetUserOrderListWithPaymentStatusAsync();
            Assert.Single(adminOrders);
            Assert.Equal("unavailable", adminOrders[0].PaymentStatus);

            // Delivered orders remain visible in user order history
            await orderRepo.ChangeOrderStatus(order.UserOrderId, "Shipped");
            await orderRepo.ChangeOrderStatus(order.UserOrderId, "Delivered");
            var userOrders = await orderRepo.GetUserOrderAsync(user.UserId);
            Assert.Single(userOrders);
            Assert.Equal("Delivered", userOrders[0].Status);
        }

        [Fact]
        public async Task AddUserOrderAsync_RejectsUnpaidOrMismatchedPayment()
        {
            using var fx = new TestDbFixture();
            var user = fx.SeedUser("buyer2@example.com");
            var addr = fx.SeedAddress(user.UserId, isDefault: true);
            var (_, _, product) = fx.SeedProduct(price: 500m, stock: 5);

            var cartRepo = new UserCartRepository(fx.Mapper, fx.Context);
            await cartRepo.AddProductInCart(user.UserId, new AddUserCartDTO { ProductId = product.ProductId });

            var payment = new FakePaymentService { OverridePaidAmount = 1m };
            var orderRepo = new UserOrderRepository(fx.Context, fx.Mapper, payment, NullLogger<UserOrderRepository>.Instance);

            await Assert.ThrowsAsync<BadRequestException>(() =>
                orderRepo.AddUserOrderAsync(user.UserId, new AddUserOrderDTO { PaymentId = "pay_tampered", UserAddressId = addr.UserAddressId }));

            Assert.Empty(await fx.Context.UserOrders.ToListAsync());
            Assert.Equal(1, await cartRepo.GetUserCartCount(user.UserId));
        }
    }

    public class CatalogRepositoryTests
    {
        private static IFormFile CreateFakeImage(string fileName, string contentType, int bytes = 32)
        {
            var stream = new MemoryStream(new byte[bytes]);
            return new FormFile(stream, 0, stream.Length, "Image", fileName)
            {
                Headers = new HeaderDictionary(),
                ContentType = contentType
            };
        }

        [Fact]
        public async Task ProductRepository_FilteredPaginationUsesFilteredCount()
        {
            using var fx = new TestDbFixture();
            fx.SeedProduct("BrandA", "Shoes", price: 100m);
            fx.SeedProduct("BrandA", "Shoes", price: 200m);
            fx.SeedProduct("BrandB", "Hats", price: 300m);

            var repo = new ProductRepository(fx.Context, fx.Environment, fx.Mapper);
            var page = await repo.GetProductsWithFiltersWithPaginationAsync(1, 1, null, null, "Shoes", null, null, null, false);

            Assert.Equal(2, page.TotalCount);
            Assert.Equal(2, page.TotalPages);
            Assert.Single(page.ProductList);

            await Assert.ThrowsAsync<BadRequestException>(() => repo.GetAllProductsUsingPaginationAsync(0, 10));
            await Assert.ThrowsAsync<BadRequestException>(() => repo.GetAllProductsUsingPaginationAsync(1, 0));
        }

        [Fact]
        public async Task ProductRepository_UpdateImageWithoutCategoryId_SucceedsAndValidatesFileType()
        {
            using var fx = new TestDbFixture();
            var (_, _, product) = fx.SeedProduct("BrandA", "Shirts", price: 150m);
            var repo = new ProductRepository(fx.Context, fx.Environment, fx.Mapper);

            await Assert.ThrowsAsync<BadRequestException>(() =>
                repo.UpdateProductAsync(product.ProductId, new UpdateProductDTO
                {
                    Image = CreateFakeImage("shell.exe", "application/octet-stream")
                }));

            var ok = await repo.UpdateProductAsync(product.ProductId, new UpdateProductDTO
            {
                Image = CreateFakeImage("shirt.png", "image/png")
            });

            Assert.True(ok);
            var updated = await repo.GetProduct(product.ProductId);
            Assert.EndsWith(".png", updated.ImagePath);
            Assert.StartsWith("images/shirts/", updated.ImagePath);
        }

        [Fact]
        public async Task BrandAndCategoryRepositories_PreventDuplicatesAndDeletesWithProducts()
        {
            using var fx = new TestDbFixture();
            var (brand, category, _) = fx.SeedProduct("Nike", "Running", price: 99m);
            var brandRepo = new BrandRepository(fx.Context, fx.Mapper);
            var catRepo = new CategoryRepository(fx.Context, fx.Mapper);

            Assert.True(await brandRepo.UpdateBrandAsync(brand.BrandId, new CreateUpdateBrandDto { BrandName = "Nike" }));
            await Assert.ThrowsAsync<ConflictException>(() => brandRepo.AddBrandAsync(new CreateUpdateBrandDto { BrandName = "nike" }));
            await Assert.ThrowsAsync<ConflictException>(() => brandRepo.DeleteBrandAsync(brand.BrandId));
            await Assert.ThrowsAsync<ConflictException>(() => catRepo.DeleteCategoryAsync(category.CategoryId));
        }
    }
}
