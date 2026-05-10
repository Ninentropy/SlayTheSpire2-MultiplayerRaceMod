using System.Linq;
using MegaCrit.Sts2.Core.Models;

namespace Sts2_4v4_Mod.Rendering;

internal static class CharacterLookup
{
    public static CharacterModel? FindByTypeName(string typeName)
    {
        if (string.IsNullOrEmpty(typeName)) return null;
        return ModelDb.AllCharacters.FirstOrDefault(c => c.GetType().Name == typeName);
    }
}