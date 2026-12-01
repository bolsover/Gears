using System;
using System.ComponentModel;

namespace Bolsover.Gears.Model;
public class SymbolAttribute : Attribute
{
    public string Symbol { get; }

    public SymbolAttribute(string symbol)
    {
        Symbol = symbol;
    }
}