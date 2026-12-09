

using System;

namespace Keraakyla;

/// <summary>
/// Ohjelman aloituspisteen sisältävä luokka.
/// </summary>
public static class Ohjelma
{
    /// <summary>
    /// Käynnistää pelin.
    /// </summary>
    public static void Main()
    {
        using var peli = new keraakyla();
        peli.Run();
    }
}