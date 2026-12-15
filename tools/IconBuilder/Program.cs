using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

if (args.Length != 2) throw new ArgumentException("Usage: IconBuilder input.png output.ico");
var source = new BitmapImage(); source.BeginInit(); source.CacheOption = BitmapCacheOption.OnLoad; source.UriSource = new Uri(Path.GetFullPath(args[0])); source.EndInit(); source.Freeze();
int[] sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256];
var images = new List<byte[]>();
foreach (var size in sizes)
{
    var scale = Math.Min((double)size / source.PixelWidth, (double)size / source.PixelHeight);
    var resized = new TransformedBitmap(source, new ScaleTransform(scale, scale)); resized.Freeze();
    var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(resized));
    using var memory = new MemoryStream(); encoder.Save(memory); images.Add(memory.ToArray());
}
using var output = new BinaryWriter(File.Create(args[1]));
output.Write((ushort)0); output.Write((ushort)1); output.Write((ushort)sizes.Length);
var offset = 6 + sizes.Length * 16;
for (var i = 0; i < sizes.Length; i++)
{
    output.Write((byte)(sizes[i] == 256 ? 0 : sizes[i])); output.Write((byte)(sizes[i] == 256 ? 0 : sizes[i]));
    output.Write((byte)0); output.Write((byte)0); output.Write((ushort)1); output.Write((ushort)32);
    output.Write(images[i].Length); output.Write(offset); offset += images[i].Length;
}
foreach (var image in images) output.Write(image);
