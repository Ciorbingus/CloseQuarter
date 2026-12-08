using System.Globalization;
using System.Numerics;
using Silk.NET.OpenGL;
using StbImageSharp;

namespace CloseQuarter.Client.Graphics;

public class MyMaterial
{
    public string Name { get; set; } = "default";
    public Vector3 DiffuseColor { get; set; } = Vector3.One;
    public float Opacity { get; set; } = 1.0f;
    public uint DiffuseTextureId { get; set; } = 0;
}

public class MySubMesh : IDisposable
{
    private readonly GL _gl;
    public uint Vao { get; }
    public uint Vbo { get; }
    public int VertexCount { get; }
    public MyMaterial Material { get; }

    public MySubMesh(GL gl, float[] vertexData, MyMaterial material)
    {
        _gl = gl;
        Material = material;
        VertexCount = vertexData.Length / 8;

        Vao = _gl.GenVertexArray();
        Vbo = _gl.GenBuffer();

        _gl.BindVertexArray(Vao);
        _gl.BindBuffer(BufferTargetARB.ArrayBuffer, Vbo);

        unsafe
        {
            fixed (float* ptr = vertexData)
            {
                _gl.BufferData(BufferTargetARB.ArrayBuffer, (nuint)(vertexData.Length * sizeof(float)), ptr, BufferUsageARB.StaticDraw);
            }
        }

        uint stride = 8 * sizeof(float);

        _gl.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, stride, 0);
        _gl.EnableVertexAttribArray(0);

        _gl.VertexAttribPointer(1, 2, VertexAttribPointerType.Float, false, stride, 3 * sizeof(float));
        _gl.EnableVertexAttribArray(1);

        _gl.VertexAttribPointer(2, 3, VertexAttribPointerType.Float, false, stride, 5 * sizeof(float));
        _gl.EnableVertexAttribArray(2);

        _gl.BindVertexArray(0);
    }

    public void Draw()
    {
        if (VertexCount == 0) return;
        _gl.BindVertexArray(Vao);
        _gl.DrawArrays(PrimitiveType.Triangles, 0, (uint)VertexCount);
        _gl.BindVertexArray(0);
    }

    public void Dispose()
    {
        _gl.DeleteBuffer(Vbo);
        _gl.DeleteVertexArray(Vao);
    }
}

public class MyMesh : IDisposable
{
    private readonly GL _gl;
    private readonly List<MySubMesh> _subMeshes = new();
    private readonly List<uint> _ownedTextures = new();

    public IReadOnlyList<MySubMesh> SubMeshes => _subMeshes;

    public MyMesh(GL gl, string objFilePath)
    {
        _gl = gl;
        ParseObjWithMtl(objFilePath);
    }

    // Păstrăm metoda Draw() pentru compatibilitate dacă vrei să randezi rapid fără materiale
    public void Draw()
    {
        foreach (var sub in _subMeshes)
        {
            sub.Draw();
        }
    }

    private void ParseObjWithMtl(string objPath)
    {
        if (!File.Exists(objPath))
            throw new FileNotFoundException($"[MyMesh] OBJ file not found: {objPath}");

        string baseDir = Path.GetDirectoryName(objPath) ?? string.Empty;

        var positions = new List<Vector3>();
        var uvs = new List<Vector2>();
        var normals = new List<Vector3>();

        var materials = new Dictionary<string, MyMaterial>();
        var defaultMaterial = new MyMaterial();
        materials["default"] = defaultMaterial;

        var groupedVertices = new Dictionary<string, List<float>>
        {
            ["default"] = new List<float>()
        };
        string currentMaterialName = "default";

        foreach (var rawLine in File.ReadLines(objPath))
        {
            string line = rawLine.Trim();
            if (string.IsNullOrEmpty(line) || line.StartsWith('#')) continue;

            string[] parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) continue;

            switch (parts[0])
            {
                case "mtllib" when parts.Length >= 2:
                    string mtlFileName = string.Join(" ", parts.Skip(1));
                    string mtlPath = Path.Combine(baseDir, mtlFileName);
                    if (File.Exists(mtlPath))
                    {
                        LoadMtlFile(mtlPath, baseDir, materials);
                    }
                    else
                    {
                        Console.WriteLine($"[MyMesh Warning] MTL file not found: {mtlPath}");
                    }
                    break;

                case "usemtl" when parts.Length >= 2:
                    currentMaterialName = string.Join(" ", parts.Skip(1));
                    if (!materials.ContainsKey(currentMaterialName))
                    {
                        materials[currentMaterialName] = new MyMaterial { Name = currentMaterialName };
                    }
                    if (!groupedVertices.ContainsKey(currentMaterialName))
                    {
                        groupedVertices[currentMaterialName] = new List<float>();
                    }
                    break;

                case "v" when parts.Length >= 4:
                    positions.Add(new Vector3(ParseFloat(parts[1]), ParseFloat(parts[2]), ParseFloat(parts[3])));
                    break;

                case "vt" when parts.Length >= 3:
                    uvs.Add(new Vector2(ParseFloat(parts[1]), 1.0f - ParseFloat(parts[2])));
                    break;

                case "vn" when parts.Length >= 4:
                    normals.Add(Vector3.Normalize(new Vector3(ParseFloat(parts[1]), ParseFloat(parts[2]), ParseFloat(parts[3]))));
                    break;

                case "f" when parts.Length >= 4:
                    var targetList = groupedVertices[currentMaterialName];
                    int faceVerts = parts.Length - 1;

                    for (int i = 1; i < faceVerts - 1; i++)
                    {
                        var v0 = ParseFaceVertex(parts[1], positions, uvs, normals);
                        var v1 = ParseFaceVertex(parts[i + 1], positions, uvs, normals);
                        var v2 = ParseFaceVertex(parts[i + 2], positions, uvs, normals);

                        if (normals.Count == 0)
                        {
                            Vector3 edge1 = v1.Pos - v0.Pos;
                            Vector3 edge2 = v2.Pos - v0.Pos;
                            Vector3 faceNormal = Vector3.Normalize(Vector3.Cross(edge1, edge2));
                            v0.Normal = v1.Normal = v2.Normal = faceNormal;
                        }

                        AppendVertex(targetList, v0);
                        AppendVertex(targetList, v1);
                        AppendVertex(targetList, v2);
                    }
                    break;
            }
        }

        foreach (var (matName, verts) in groupedVertices)
        {
            if (verts.Count == 0) continue;
            var mat = materials.TryGetValue(matName, out var foundMat) ? foundMat : defaultMaterial;
            _subMeshes.Add(new MySubMesh(_gl, verts.ToArray(), mat));
        }
    }

    private void LoadMtlFile(string mtlPath, string baseDir, Dictionary<string, MyMaterial> materials)
    {
        MyMaterial? currentMat = null;

        foreach (var rawLine in File.ReadLines(mtlPath))
        {
            string line = rawLine.Trim();
            if (string.IsNullOrEmpty(line) || line.StartsWith('#')) continue;

            string[] parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) continue;

            switch (parts[0])
            {
                case "newmtl" when parts.Length >= 2:
                    string name = string.Join(" ", parts.Skip(1));
                    currentMat = new MyMaterial { Name = name };
                    materials[name] = currentMat;
                    break;

                case "Kd" when currentMat != null && parts.Length >= 4:
                    currentMat.DiffuseColor = new Vector3(
                        ParseFloat(parts[1]),
                        ParseFloat(parts[2]),
                        ParseFloat(parts[3])
                    );
                    break;

                case "d" when currentMat != null && parts.Length >= 2:
                    currentMat.Opacity = ParseFloat(parts[1]);
                    break;

                case "Tr" when currentMat != null && parts.Length >= 2:
                    currentMat.Opacity = 1.0f - ParseFloat(parts[1]);
                    break;

                case "map_Kd" when currentMat != null && parts.Length >= 2:
                    // Pe Linux convertim backslash-ul (\) din MTL în separatorul nativ (/)
                    string texFileName = parts[^1].Replace('\\', Path.DirectorySeparatorChar);
                    string texPath = Path.Combine(baseDir, texFileName);

                    if (File.Exists(texPath))
                    {
                        uint texId = LoadTexture2D(texPath);
                        currentMat.DiffuseTextureId = texId;
                        _ownedTextures.Add(texId);
                    }
                    else
                    {
                        Console.WriteLine($"[MyMesh Warning] MTL texture not found: {texPath}");
                    }
                    break;
            }
        }
    }

    private uint LoadTexture2D(string imagePath)
    {
        using var stream = File.OpenRead(imagePath);
        var image = ImageResult.FromStream(stream, ColorComponents.RedGreenBlueAlpha);

        uint tex = _gl.GenTexture();
        _gl.BindTexture(TextureTarget.Texture2D, tex);

        unsafe
        {
            fixed (byte* ptr = image.Data)
            {
                _gl.TexImage2D(
                    TextureTarget.Texture2D,
                    0,
                    InternalFormat.Rgba,
                    (uint)image.Width,
                    (uint)image.Height,
                    0,
                    PixelFormat.Rgba,
                    PixelType.UnsignedByte,
                    ptr
                );
            }
        }

        _gl.GenerateMipmap(TextureTarget.Texture2D);
        _gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.Repeat);
        _gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.Repeat);
        _gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.LinearMipmapLinear);
        _gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Linear);

        _gl.BindTexture(TextureTarget.Texture2D, 0);
        return tex;
    }

    private struct VertexData
    {
        public Vector3 Pos;
        public Vector2 Uv;
        public Vector3 Normal;
    }

    private static VertexData ParseFaceVertex(string token, List<Vector3> positions, List<Vector2> uvs, List<Vector3> normals)
    {
        string[] indices = token.Split('/');

        int posIdx = ResolveIndex(int.Parse(indices[0], CultureInfo.InvariantCulture), positions.Count);
        Vector3 pos = positions[posIdx];

        Vector2 uv = Vector2.Zero;
        if (indices.Length > 1 && !string.IsNullOrEmpty(indices[1]))
        {
            int uvIdx = ResolveIndex(int.Parse(indices[1], CultureInfo.InvariantCulture), uvs.Count);
            if (uvIdx >= 0 && uvIdx < uvs.Count) uv = uvs[uvIdx];
        }

        Vector3 normal = Vector3.UnitY;
        if (indices.Length > 2 && !string.IsNullOrEmpty(indices[2]))
        {
            int normIdx = ResolveIndex(int.Parse(indices[2], CultureInfo.InvariantCulture), normals.Count);
            if (normIdx >= 0 && normIdx < normals.Count) normal = normals[normIdx];
        }

        return new VertexData { Pos = pos, Uv = uv, Normal = normal };
    }

    private static int ResolveIndex(int objIndex, int count) => objIndex > 0 ? objIndex - 1 : count + objIndex;

    private static void AppendVertex(List<float> list, VertexData v)
    {
        list.Add(v.Pos.X); list.Add(v.Pos.Y); list.Add(v.Pos.Z);
        list.Add(v.Uv.X);  list.Add(v.Uv.Y);
        list.Add(v.Normal.X); list.Add(v.Normal.Y); list.Add(v.Normal.Z);
    }

    private static float ParseFloat(string s) => float.Parse(s, CultureInfo.InvariantCulture);

    public void Dispose()
    {
        foreach (var sub in _subMeshes) sub.Dispose();
        _subMeshes.Clear();

        foreach (var tex in _ownedTextures) _gl.DeleteTexture(tex);
        _ownedTextures.Clear();
    }
}