using System;

/// <summary>
/// The secret every save is encrypted with (<see cref="GameSaves"/>). NEVER change it: the saves of every player were
/// encrypted with it, and with another one none of them can be read - the game would start over.
/// </summary>
/// <remarks>Public for the editor's save tools (Tools > Saves).</remarks>
public static class SaveEncryptionSecret
{
    // 32 random bytes, base64.
    private const string Value = "+tqEQXHzpzdUd70bKKrEBirDW6zIFmNbnO5+1aMMuso=";

    public static byte[] Bytes()
    {
        return Convert.FromBase64String(Value);
    }
}
