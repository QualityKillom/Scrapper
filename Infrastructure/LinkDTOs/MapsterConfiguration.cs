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
            .Map(dest => dest.Shop, src => src.Shop != null ? src.Shop.Name : null)
            .Map(dest => dest.Category, src => src.Category != null ? src.Category.Name : null)
            .Map(dest => dest.LinkType, src => src.LinkType);  

        // ========== Shop Mappings ==========
        TypeAdapterConfig<Shop, ShopResponseWeb>
            .NewConfig()
            .IgnoreNonMapped(true)
            .Map(dest => dest.Id, src => src.Id)
            .Map(dest => dest.Name, src => src.Name)
            .Map(dest => dest.Domain, src => src.Domain)
            .Map(dest => dest.IsActive, src => src.IsActive);

        // Игнорируем Navigation properties при создании
        TypeAdapterConfig<CreateShopRequest, Shop>
            .NewConfig()
            .Ignore(dest => dest.Id)
            .Ignore(dest => dest.Links)
            .Ignore(dest => dest.Components)
            .Ignore(dest => dest.CreatedAt)
            .Ignore(dest => dest.UpdatedAt)
            .Ignore(dest => dest.IsActive);

        // ========== Category Mappings ==========
        TypeAdapterConfig<Category, CategoryResponseWeb>
            .NewConfig()
            .IgnoreNonMapped(true)
            .Map(dest => dest.Id, src => src.Id)
            .Map(dest => dest.Name, src => src.Name)
            .Map(dest => dest.IsActive, src => src.IsActive)
            .Map(dest => dest.Pattern, src => src.Setting.Pattern);
        
        TypeAdapterConfig<CreateCategoryRequest, Category>
            .NewConfig()
            .Ignore(dest => dest.Id)
            .Ignore(dest => dest.Setting)
            .Ignore(dest => dest.SettingId)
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
        TypeAdapterConfig<LinkType, LinkTypeResponseWeb>
            .NewConfig()
            .IgnoreNonMapped(true)
            .Map(dest => dest.Id, src => src.Id)
            .Map(dest => dest.Type, src => src.Type)
            .Map(dest => dest.IsActive, src => src.IsActive);
        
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
            .Ignore(dest => dest.Category);

        // ========== Глобальные настройки ==========
        TypeAdapterConfig.GlobalSettings.Default
            .PreserveReference(true) // Для circular references
            .MaxDepth(3); // Ограничение глубины маппинга
    }
}