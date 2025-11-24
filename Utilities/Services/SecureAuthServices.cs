using MyPortafolio.Models;

namespace MyPortafolio.Utilities.Services
{
    // Services/SecureAuthService.cs
    // Models/User.cs
    

    // Services/SimpleAuthService.cs
    public class SecureAuthService
    {
        private readonly List<User> _users = new()
    {
        new User { Username = "admin", Password = "Fp0517082007", Role = "Admin" },
        new User { Username = "user", Password = "user123", Role = "User" }
    };

        public User Authenticate(string username, string password)
        {
            return _users.FirstOrDefault(u =>
                u.Username == username && 
                u.Password == password);
        }
    }
}
