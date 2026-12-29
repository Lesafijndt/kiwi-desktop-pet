using System;
using System.IO;

namespace KiwiCoreTests
{
    internal static class Program
    {
        public static int Main(string[] args)
        {
            global::Verification.Main();
            global::MotionVerification.Main();
            global::RoutineVerification.Main();
            global::CoreVerification.RunAll();
            VerifyAssets();
            Console.WriteLine("ALL CORE TESTS PASSED");
            return 0;
        }

        private static void VerifyAssets()
        {
            string root = FindRepoRoot();
            string sheetPath = Path.Combine(root, "assets", "spritesheet.png");
            string icoPath = Path.Combine(root, "Kiwi.ico");
            if (!File.Exists(sheetPath)) throw new Exception("Missing assets/spritesheet.png");
            if (!File.Exists(icoPath)) throw new Exception("Missing Kiwi.ico");

            byte[] png = File.ReadAllBytes(sheetPath);
            if (png.Length < 24 || png[0] != 0x89 || png[1] != 0x50 || png[2] != 0x4E || png[3] != 0x47)
                throw new Exception("Invalid PNG signature");
            int width = ReadBigEndianInt32(png, 16);
            int height = ReadBigEndianInt32(png, 20);
            if (width != SpriteAtlas.AtlasWidth || height != SpriteAtlas.AtlasHeight)
                throw new Exception(string.Format("Unexpected spritesheet size {0}x{1}", width, height));

            byte[] ico = File.ReadAllBytes(icoPath);
            if (ico.Length < 22 || ico[0] != 0 || ico[1] != 0 || ico[2] != 1 || ico[3] != 0)
                throw new Exception("Invalid ICO header");
            int count = ico[4] | (ico[5] << 8);
            if (count < 4) throw new Exception("Expected multi-resolution Kiwi.ico, found " + count);

            Console.WriteLine(string.Format("PASS: asset headers verified (spritesheet {0}x{1}, Kiwi.ico {2} sizes)", width, height, count));
        }

        private static int ReadBigEndianInt32(byte[] data, int offset)
        {
            return (data[offset] << 24) | (data[offset + 1] << 16) | (data[offset + 2] << 8) | data[offset + 3];
        }

        private static string FindRepoRoot()
        {
            string dir = Directory.GetCurrentDirectory();
            for (int i = 0; i < 6; i++)
            {
                if (File.Exists(Path.Combine(dir, "Kiwi.ico")) && Directory.Exists(Path.Combine(dir, "assets")))
                    return dir;
                DirectoryInfo parent = Directory.GetParent(dir);
                if (parent == null) break;
                dir = parent.FullName;
            }
            dir = AppContext.BaseDirectory;
            for (int i = 0; i < 8; i++)
            {
                if (File.Exists(Path.Combine(dir, "Kiwi.ico")) && Directory.Exists(Path.Combine(dir, "assets")))
                    return dir;
                DirectoryInfo parent = Directory.GetParent(dir);
                if (parent == null) break;
                dir = parent.FullName;
            }
            throw new Exception("Could not locate repo root from " + Directory.GetCurrentDirectory());
        }
    }
}
