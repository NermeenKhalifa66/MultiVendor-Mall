using AutoMapper;
using E_Commerece_Mall.Models;
using E_Commerece_Mall.DTOs.Product;
using E_Commerece_Mall.DTOs.Store;
using E_Commerece_Mall.DTOs.Order;
using E_Commerece_Mall.DTOs.Review;
using E_Commerece_Mall.DTOs.Offer;
using E_Commerece_Mall.DTOs.orderItem;


namespace E_Commerece_Mall
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            CreateMap<Product, ProductResponseDto>()
                .ForMember(dest => dest.StoreName, opt => opt.MapFrom(src => src.Store.Name))
                .ForMember(dest => dest.Discount, opt => opt.MapFrom(src =>
                    src.Offers != null && src.Offers.Any(o => o.StartDate <= DateTime.UtcNow && o.EndDate >= DateTime.UtcNow)
                        ? src.Offers.FirstOrDefault(o => o.StartDate <= DateTime.UtcNow && o.EndDate >= DateTime.UtcNow)!.NewPrice
                        : (decimal?)null
                ));

            CreateMap<ProductDto, Product>();


            CreateMap<Store, StoreResponseDto>()
               .ForMember(dest => dest.OwnerEmail, opt => opt.MapFrom(src => src.Owner.Email));

            CreateMap<StoreDto, Store>();

            CreateMap<OrderItem, OrderItemResponseDto>()
                .ForMember(dest => dest.ProductName, opt => opt.MapFrom(src => src.Product.Name))
                .ForMember(dest => dest.ProductImageUrl, opt => opt.MapFrom(src => src.Product.ImageURL));
            CreateMap<Order, OrderResponseDto>();

            CreateMap<Review, ReviewResponseDto>()
                .ForMember(dest => dest.CustomerName, opt => opt.MapFrom(src => src.User.UserName));
            CreateMap<ReviewDto, Review>();

            CreateMap<Offer, OfferResponseDto>()
                .ForMember(dest => dest.ProductName, opt => opt.MapFrom(src => src.Product.Name))
                .ForMember(dest => dest.OriginalPrice, opt => opt.MapFrom(src => src.Product.Price));
            CreateMap<OfferDto, Offer>();


        }
    }
}
