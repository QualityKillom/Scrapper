using Domain.Entities.ForLink;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.CategotyDtos;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.ComponentDtos;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.LinkDtos;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.LinkTypeDtos;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.SettingDtos;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.ShopDtos;
using Mapster;

namespace Infrastructure_Scrapper.LinkDTOs;

public class MapsterConfiguration
{
    public static void Configure()
    {
        // ========== Link Mappings ==========
        TypeAdapterConfig<Link, LinkResponse>
            .NewConfig()
            .Map(dest => dest.ShopName, src => src.Shop != null ? src.Shop.Name : null)
            .Map(dest => dest.CategoryName, src => src.Category != null ? src.Category.Name : null);

        // ========== Shop Mappings ==========
        TypeAdapterConfig<Shop, ShopResponse>
            .NewConfig();

        // Игнорируем Navigation properties при создании
        TypeAdapterConfig<CreateShopRequest, Shop>
            .NewConfig()
            .Ignore(dest => dest.Id)
            .Ignore(dest => dest.Links)
            .Ignore(dest => dest.Components)
            .Ignore(dest => dest.Setting)
            .Ignore(dest => dest.SettingId)
            .Ignore(dest => dest.CreatedAt)
            .Ignore(dest => dest.UpdatedAt)
            .Ignore(dest => dest.IsActive);

        // ========== Category Mappings ==========
        TypeAdapterConfig<Category, CategoryResponse>.NewConfig();
        
        TypeAdapterConfig<CreateCategoryRequest, Category>
            .NewConfig()
            .Ignore(dest => dest.Id)
            .Ignore(dest => dest.CreatedAt)
            .Ignore(dest => dest.UpdatedAt)
            .Ignore(dest => dest.IsActive);

        // ========== Component Mappings ==========
        TypeAdapterConfig<Component, ComponentResponse>.NewConfig();
        
        TypeAdapterConfig<CreateComponentRequest, Component>
            .NewConfig()
            .Ignore(dest => dest.Id)
            .Ignore(dest => dest.CreatedAt)
            .Ignore(dest => dest.UpdatedAt)
            .Ignore(dest => dest.IsActive)
            .Ignore(dest => dest.Shop)
            .Ignore(dest => dest.Category)
            .Ignore(dest => dest.LinkType);

        // ========== LinkType Mappings ==========
        TypeAdapterConfig<LinkType, LinkTypeResponse>.NewConfig();
        
        TypeAdapterConfig<CreateLinkTypeRequest, LinkType>
            .NewConfig()
            .Ignore(dest => dest.Id)
            .Ignore(dest => dest.CreatedAt)
            .Ignore(dest => dest.UpdatedAt)
            .Ignore(dest => dest.IsActive);

        // ========== Setting Mappings ==========
        TypeAdapterConfig<Setting, SettingResponse>.NewConfig();
        
        TypeAdapterConfig<CreateSettingRequest, Setting>
            .NewConfig()
            .Ignore(dest => dest.Id)
            .Ignore(dest => dest.CreatedAt)
            .Ignore(dest => dest.UpdatedAt)
            .Ignore(dest => dest.IsActive)
            .Ignore(dest => dest.Shop);

        // ========== Глобальные настройки ==========
        TypeAdapterConfig.GlobalSettings.Default
            .PreserveReference(true) // Для circular references
            .MaxDepth(3); // Ограничение глубины маппинга
    }
}