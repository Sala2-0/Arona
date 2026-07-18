using Global.Models.DB;
using Global.Enums;

namespace Global.Interfaces;

public interface IClanDataRepository
{
    ClanData? Get(uint id);
    void Upsert(ClanData data);
    ClanData New(uint clanId, Region region);
}