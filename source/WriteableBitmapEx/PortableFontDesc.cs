using System;

namespace System.Windows.Media.Imaging
{
    public class PortableFontDesc
    {
        public readonly string FontName;
        public readonly int EmSize;
        public readonly bool IsBold;
        public readonly bool IsItalic;
        public readonly bool IsClearType;
        public readonly double DpiXKoef;
        public readonly double DpiYKoef;

        public PortableFontDesc(string name = "Arial", int emsize = 12, bool isbold = false, bool isitalic = false, bool cleartype = false)
            : this(name, emsize, isbold, isitalic, cleartype, DpiDetector.DpiXKoef, DpiDetector.DpiYKoef)
        {
        }

        public PortableFontDesc(string name, int emsize, bool isbold, bool isitalic, bool cleartype, double dpiXKoef, double dpiYKoef)
        {
            FontName = name;
            EmSize = emsize;
            IsBold = isbold;
            IsItalic = isitalic;
            IsClearType = cleartype;
            DpiXKoef = dpiXKoef > 0 ? dpiXKoef : 1.0;
            DpiYKoef = dpiYKoef > 0 ? dpiYKoef : 1.0;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(FontName, EmSize, IsBold, IsItalic, IsClearType, DpiXKoef, DpiYKoef);
        }

        public override bool Equals(object obj)
        {
            var other = obj as PortableFontDesc;
            if (other == null)
            {
                return false;
            }
            return FontName == other.FontName
                && EmSize == other.EmSize
                && IsBold == other.IsBold
                && IsItalic == other.IsItalic
                && IsClearType == other.IsClearType
                && DpiXKoef.Equals(other.DpiXKoef)
                && DpiYKoef.Equals(other.DpiYKoef);
        }
    }
}
