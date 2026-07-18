using LiteDB;
using Global.Models.DB;
using Global.Enums;
using Global.Interfaces;

namespace Arona.Services.Repositories;

public class ClanDataRepository(ILiteDatabase db) : IClanDataRepository
{
    private readonly ILiteCollection<ClanData> _collection = db.GetCollection<ClanData>("ClanSnapshots");

    public ClanData? Get(uint id) => _collection.FindOne(x => x.Id == id);
    public void Upsert(ClanData clanData) => _collection.Upsert(clanData);
    public ClanData New(uint id, Region region) => new (){ Id = id, Region = region };
}