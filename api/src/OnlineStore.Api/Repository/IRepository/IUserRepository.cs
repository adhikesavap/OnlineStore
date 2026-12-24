using OnlineStore.Api.Models.Dto;
using OnlineStore.Api.Models;

namespace OnlineStore.Api.Repository.IRepository
{
    public interface IUserRepository
    {
        bool IsUniqueUser(string Email);
        Task<LoginResponseDTO> Login(LoginRequestDTO loginRequestDTO);
        Task<LocalUser> Register(RegisterationRequestDTO registerationRequestDTO);
    }
}
