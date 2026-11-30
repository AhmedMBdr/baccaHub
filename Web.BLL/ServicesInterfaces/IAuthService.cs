using System;
using System.Collections.Generic;
using System.Text;
using Web.BLL.DTOs;
using Microsoft.AspNetCore.Identity;

namespace Web.BLL.ServicesInterfaces
{
    public interface IAuthService
    {
        Task<IdentityResult> RegisterAsync(RegisterDto dto);
        Task<SignInResult> LoginAsync(LoginDto dto);
        Task LogoutAsync();
    }
}
