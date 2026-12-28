using System;
using System.IO;
using System.Linq;

namespace libmsstyle.Import
{
    /// <summary>
    /// Stock windows vista aero.msstyles (6.0.6002.18005, SP2 RTM, x64), compiled into libmsstyle
    /// so the importer only needs the custom style. This is the common ancestor vista sources are
    /// diffed against, the same role stock windows 7 aero plays for 7/8.x sources: diffing a vista
    /// style against win7 stock would count every vista-vs-win7 difference as a customization
    /// (including deleting colors vista never had). VisualStyle loads through LoadLibraryEx, which
    /// wants a file, so the bytes are written to %TEMP% once and reused.
    /// </summary>
    public static class VistaStockAero
    {
        private const string ResourceName = "libmsstyle.Import.vista_aero.msstyles";
        private const string MuiResourceName = "libmsstyle.Import.vista_aero.msstyles.mui";
        private const string MuiLanguage = "en-US"; // the only language stock vista aero ships

        /// <summary>
        /// The bytes also include stock vista's en-US aero.msstyles.mui, written next to the
        /// style under the style's own file name, so its string/font records resolve the way
        /// they do in the real file (see <see cref="Win7StockAero.GetPath"/>).
        /// </summary>
        public static string GetPath()
        {
            byte[] data = ReadResource(ResourceName);
            byte[] mui = ReadResource(MuiResourceName);

            // hash in the name: a different embedded copy never reuses a stale file.
            string sha = ResourceInventory.Sha1Hex(data).Substring(0, 12);
            string dir = Path.Combine(Path.GetTempPath(), "msstyleEditor");
            string path = Path.Combine(dir, $"vista_aero-{sha}.msstyles");
            string muiPath = Path.Combine(dir, MuiLanguage, Path.GetFileName(path) + ".mui");

            WriteIfDifferent(path, data);
            WriteIfDifferent(muiPath, mui);
            return path;
        }

        private static byte[] ReadResource(string name)
        {
            using (var s = typeof(VistaStockAero).Assembly.GetManifestResourceStream(name))
            {
                if (s == null) throw new FileNotFoundException("stock vista aero isn't embedded in this libmsstyle build");
                var ms = new MemoryStream();
                s.CopyTo(ms);
                return ms.ToArray();
            }
        }

        private static void WriteIfDifferent(string path, byte[] data)
        {
            if (File.Exists(path) && File.ReadAllBytes(path).SequenceEqual(data)) return;

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllBytes(tmp, data);
            try
            {
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
            }
            catch (IOException)
            {
                // another instance won the race and may have it mapped; its copy is identical.
                File.Delete(tmp);
                if (!File.Exists(path)) throw;
            }
        }
    }
}
