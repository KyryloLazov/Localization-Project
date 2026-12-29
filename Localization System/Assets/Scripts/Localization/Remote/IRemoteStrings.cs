using System.Collections.Generic;
using UnityEngine;

public interface IRemoteStrings
{
    bool TryReadCached(string language, out Dictionary<string, string> strings);
    Awaitable<Dictionary<string, string>> FetchUpdateAsync(string language);
}
