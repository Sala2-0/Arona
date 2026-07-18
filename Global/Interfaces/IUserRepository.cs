using Global.Models.DB;

namespace Global.Interfaces;

public interface IUserRepository
{
    User GetUser(ulong id);
    void NewUser(ulong id);
    void Upsert(User user);
}