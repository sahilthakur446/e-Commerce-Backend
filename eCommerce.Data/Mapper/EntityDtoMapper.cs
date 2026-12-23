using AutoMapper;
using eCommerce.Data.DTOs;
using eCommerce.Data.Models;
using eCommerce.Utilities;

namespace eCommerce.Data.Mapper
{
    public class EntityDtoMapper : Profile
    {
        public EntityDtoMapper()
        {
            // ProductMapper
            CreateMap<Product, AddProductDTO>();
            CreateMap<Product, ProductInfoDTO>()
                .ForMember(dto => dto.BrandName, conf => conf.MapFrom(p => p.Brand.BrandName))
                .ForMember(dto => dto.CategoryName, conf => conf.MapFrom(p => p.Category.CategoryName))
                .ForMember(dto => dto.TargetGender, conf => conf.MapFrom(p => GenderConverter.GetTargetGenderString(p.TargetGender)))
                .ForMember(dto => dto.IsNew, conf => conf.MapFrom(p => p.IsNew));
            CreateMap<AddProductDTO, Product>()
                .ForMember(p => p.TargetGender, conf => conf.MapFrom(dto => GenderConverter.GetTargetGender(dto.TargetGender)))
                .ForMember(p => p.ImagePath, conf => conf.Ignore());

            // UserAddressMapper
            CreateMap<AddUserAddressDTO, UserAddress>();
            CreateMap<UserAddressDTO, UserAddress>();
            CreateMap<UserAddress, UserAddressDTO>();

            // UserWishlistMapper
            CreateMap<UserWishlist, GetUserWishlistDTO>()
                .ForMember(dto => dto.ProductName, conf => conf.MapFrom(p => p.Product.ProductName))
                .ForMember(dto => dto.Price, conf => conf.MapFrom(p => p.Product.Price))
                .ForMember(dto => dto.ImagePath, conf => conf.MapFrom(p => p.Product.ImagePath))
                .ForMember(dto => dto.StockQuantity, conf => conf.MapFrom(p => p.Product.StockQuantity))
                .ForMember(dto => dto.BrandName, conf => conf.MapFrom(p => p.Product.Brand.BrandName));
            CreateMap<AddUserWishlistDTO, UserWishlist>();

            // UserCartMapper
            CreateMap<UserCart, GetUserCartDTO>()
                .ForMember(dto => dto.ProductName, conf => conf.MapFrom(p => p.Product.ProductName))
                .ForMember(dto => dto.Price, conf => conf.MapFrom(p => p.Product.Price))
                .ForMember(dto => dto.ImagePath, conf => conf.MapFrom(p => p.Product.ImagePath))
                .ForMember(dto => dto.StockQuantity, conf => conf.MapFrom(p => p.Product.StockQuantity))
                .ForMember(dto => dto.BrandName, conf => conf.MapFrom(p => p.Product.Brand.BrandName));
            CreateMap<AddUserCartDTO, UserCart>();

            // UserOrderMapper
            CreateMap<UserOrderItem, OrderItemDetailsDTO>()
                .ForMember(dto => dto.ProductName, conf => conf.MapFrom(p => p.Product.ProductName))
                .ForMember(dto => dto.ImagePath, conf => conf.MapFrom(p => p.Product.ImagePath))
                .ForMember(dto => dto.BrandName, conf => conf.MapFrom(p => p.Product.Brand.BrandName));
            CreateMap<UserOrder, OrderDetailsDTO>()
                .ForMember(dto => dto.Status, conf => conf.MapFrom(o => o.Status.ToString()))
                .ForMember(dto => dto.OrderItems, conf => conf.MapFrom(o => o.UserOrderItems));
            CreateMap<UserOrder, AdminOrderDetailsDTO>()
                .ForMember(dto => dto.Status, conf => conf.MapFrom(o => o.Status.ToString()))
                .ForMember(dto => dto.OrderItems, conf => conf.MapFrom(o => o.UserOrderItems))
                .ForMember(dto => dto.PaymentStatus, conf => conf.Ignore());
        }
    }
}
