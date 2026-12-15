using AutoMapper;
using Pharmacy_Warehouse_Application.DTO.Auth;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Common.Mappings
{
    public sealed class MappingProfile : Profile
    {
        public MappingProfile()
        {
            CreateMap<User, ResponseUserDto>().ReverseMap();
        }
    }
}

