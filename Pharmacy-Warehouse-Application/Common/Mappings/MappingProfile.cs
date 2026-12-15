using AutoMapper;
using Pharmacy_Warehouse_Application.DTO.Auth;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Common.Mappings
{
    public sealed class MappingProfile : Profile
    {
        public MappingProfile()
        {
            // Reverse mapping is not configured: the rewritten User entity has a
            // protected constructor and private setters, so AutoMapper cannot build it
            // from a DTO. Only User -> ResponseUserDto is used.
            CreateMap<User, ResponseUserDto>();
        }
    }
}

