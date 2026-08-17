using System;

namespace Framework.Data
{
    [AttributeUsage(AttributeTargets.Field, Inherited = true, AllowMultiple = false)]
    public sealed class SheetPreserveAttribute : Attribute
    {
    }
}
