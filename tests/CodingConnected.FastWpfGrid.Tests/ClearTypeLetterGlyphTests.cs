using System.Drawing;
using System.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using NUnit.Framework;

namespace CodingConnected.FastWpfGrid.Tests
{
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    [NonParallelizable]
    public class ClearTypeLetterGlyphTests
    {
        [TearDown]
        public void TearDown()
        {
            DpiDetector.Reset();
        }

        [Test]
        public void GlyphSizeFollowsWindowDpi()
        {
            var typeface = new Typeface("Arial");
            Assert.That(typeface.TryGetGlyphTypeface(out var glyphTypeface), Is.True);

            using (var font = new Font("Arial", 11f * 76f / 92f, FontStyle.Regular))
            {
                DpiDetector.SetKoefs(1, 1);
                var letterAt100 = ClearTypeLetterGlyph.CreateGlyph(glyphTypeface, font, 11, 'M', Colors.Black, Colors.White);
                var spaceAt100 = ClearTypeLetterGlyph.CreateGlyph(glyphTypeface, font, 11, ' ', Colors.Black, Colors.White);

                DpiDetector.SetKoefs(2, 2);
                var letterAt200 = ClearTypeLetterGlyph.CreateGlyph(glyphTypeface, font, 11, 'M', Colors.Black, Colors.White);
                var spaceAt200 = ClearTypeLetterGlyph.CreateGlyph(glyphTypeface, font, 11, ' ', Colors.Black, Colors.White);

                Assert.That(letterAt100, Is.Not.Null);
                Assert.That(letterAt100.Items, Is.Not.Empty);
                Assert.That(letterAt200.Width, Is.EqualTo(letterAt100.Width * 2).Within(2));
                Assert.That(letterAt200.Height, Is.EqualTo(letterAt100.Height * 2).Within(2));
                Assert.That(spaceAt200.Width, Is.EqualTo(spaceAt100.Width * 2).Within(1));
            }
        }
    }
}
