using System.Linq;
using MegaCrit.Sts2.Core.Models;

namespace RaceTheSpire.Rendering;

internal static class CharacterLookup
{
    public static CharacterModel? FindByTypeName(string typeName)
    {
        if (string.IsNullOrEmpty(typeName)) return null;
        return ModelDb.AllCharacters.FirstOrDefault(c => c.GetType().Name == typeName);
    }
}