using LiteDB;
using Global.Models.DB;
using Global.Interfaces;

namespace Arona.Services.Repositories;

public class UserRepository(ILiteDatabase db) : IUserRepository
{
    private readonly ILiteCollection<User> _users = db.GetCollection<User>("Users");
    
    public User GetUser(ulong id) => _users.FindOne(x => x.Id == id) ?? new User{ Id = id };

    public void NewUser(ulong id) => _users.Insert(new User{ Id = id });

    public void Upsert(User user) => _users.Upsert(user);
}