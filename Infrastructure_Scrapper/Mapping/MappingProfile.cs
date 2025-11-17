using AutoMapper;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos;

namespace Infrastructure_Scrapper.Mapping
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            CreateMap<CaseLink, CaseLinkDto>();
            CreateMap<CPULink, CPULinkDto>(); 
            CreateMap<DefaultLink, DefaultLinkDto>();
            CreateMap<GPULink, GPULinkDto>();
            CreateMap<MotherboardLink, MotherboardLinkDto>(); 
            CreateMap<PcCoolingLink, PcCoolingLinkDto>();
            CreateMap<PSULink, PSULinkDto>();
            CreateMap<RAMLink, RAMLinkDto>(); 
            CreateMap<StorageDeviceLink, StorageDeviceLinkDto>();
        }
    }
}