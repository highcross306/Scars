using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace Scars.Editor
{
    // 웹 빌드의 큰 파일(data · wasm)을 gzip으로 압축하고 일정한 크기로 나눈 뒤, 시작 페이지의 파일 목록을 바꾼다
    // 나누는 이유: 파일 하나의 크기 제한이 있는 곳에도 올릴 수 있고, 받기에 실패한 조각만 다시 받는다
    // Unity 기능을 쓰지 않아 에디터 없이도 시험할 수 있다
    public static class WebBuildPacker
    {
        public const int PartSize = 7000000;
        const string Marker = "/*SCARS_BUILD*/";

        // 잔흔 시작 페이지가 아니면 아무것도 하지 않고 false
        public static bool Pack(string outputPath)
        {
            string page = Path.Combine(outputPath, "index.html");
            if (!File.Exists(page)) return false;
            string html = File.ReadAllText(page);
            int start = html.IndexOf(Marker, StringComparison.Ordinal);
            int end = start < 0 ? -1 : html.IndexOf(Marker, start + Marker.Length, StringComparison.Ordinal);
            if (end < 0) return false;

            string build = Path.Combine(outputPath, "Build");
            string data = Single(build, "*.data");
            string wasm = Single(build, "*.wasm");
            foreach (var old in Directory.GetFiles(build, "*.bin")) File.Delete(old);

            string list = "{\"packed\":true,\"data\":[" + Split(data, build, "data") + "],\"wasm\":[" + Split(wasm, build, "wasm") + "]}";
            html = html.Substring(0, start + Marker.Length) + list + html.Substring(end);
            File.WriteAllText(page, html, new UTF8Encoding(false));
            File.Delete(data);
            File.Delete(wasm);
            return true;
        }

        static string Single(string folder, string pattern)
        {
            var found = Directory.GetFiles(folder, pattern);
            if (found.Length != 1)
                throw new InvalidOperationException("Build 폴더에 " + pattern + " 파일이 하나 있어야 한다 (지금 " + found.Length
                    + "개). Player Settings > WebGL > Publishing Settings > Compression Format이 Disabled인지 확인할 것");
            return found[0];
        }

        static string Split(string source, string folder, string id)
        {
            string packed = source + ".packing";
            try
            {
                using (var input = File.OpenRead(source))
                using (var output = File.Create(packed))
                using (var gzip = new GZipStream(output, CompressionLevel.Optimal))
                    input.CopyTo(gzip);

                var names = new List<string>();
                using (var input = File.OpenRead(packed))
                {
                    while (input.Position < input.Length)
                    {
                        var part = new byte[(int)Math.Min(PartSize, input.Length - input.Position)];
                        int read = 0;
                        while (read < part.Length)
                        {
                            int n = input.Read(part, read, part.Length - read);
                            if (n == 0) throw new EndOfStreamException(packed);
                            read += n;
                        }
                        string name = id + "-" + names.Count + ".bin";
                        File.WriteAllBytes(Path.Combine(folder, name), part);
                        // 내용이 바뀌면 주소도 바뀌게 해서, 브라우저에 남은 예전 조각과 섞이지 않게 한다
                        names.Add("\"Build/" + name + "?v=" + Hash(part) + "\"");
                    }
                }
                return string.Join(",", names);
            }
            finally
            {
                File.Delete(packed);
            }
        }

        static string Hash(byte[] bytes)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").Substring(0, 12).ToLowerInvariant();
        }
    }
}
