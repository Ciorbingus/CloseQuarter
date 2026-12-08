using System.Numerics;
using Silk.NET.OpenGL;
using CloseQuarter.Client.Graphics;

namespace CloseQuarter.Client.Managers;


public class PropManager : IDisposable
{
    private readonly GL _gl;
    private readonly Dictionary<string, MyMesh> _meshCache = new();
    private readonly List<ModelInstance> _props = new();

    public IReadOnlyList<ModelInstance> Props => _props;

    public PropManager(GL gl)
    {
        _gl = gl;
    }

    public MyMesh LoadMesh(string objPath)
    {
        string resolvedPath = ResolveAssetPath(objPath);

        if (_meshCache.TryGetValue(resolvedPath, out var existing))
            return existing;

        var mesh = new MyMesh(_gl, resolvedPath);
        _meshCache[resolvedPath] = mesh;
        Console.WriteLine($"[PropManager] Loaded OBJ: {resolvedPath}");
        return mesh;
    }

    public ModelInstance SpawnProp(
        string objPath,
        Vector3 position,
        Vector3? rotationDegrees = null,
        Vector3? scale = null,
        uint textureId = 0,
        Vector3? colorTint = null)
    {
        var mesh = LoadMesh(objPath);
        var instance = new ModelInstance(mesh, textureId)
        {
            Position = position,
            RotationDegrees = rotationDegrees ?? Vector3.Zero,
            Scale = scale ?? Vector3.One,
            ColorTint = colorTint ?? Vector3.One
        };

        _props.Add(instance);
        return instance;
    }

    public void ClearInstances() => _props.Clear();

    private static string ResolveAssetPath(string path)
    {
        if (File.Exists(path)) return path;

        string cleanPath = path.Replace("./CloseQuarter.Client/", "")
                               .Replace("CloseQuarter.Client/", "");

        string inBaseDir = Path.Combine(AppContext.BaseDirectory, cleanPath);
        if (File.Exists(inBaseDir)) return inBaseDir;

        string inProjectDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", cleanPath));
        if (File.Exists(inProjectDir)) return inProjectDir;

        return path;
    }

    public void Dispose()
    {
        foreach (var mesh in _meshCache.Values)
        {
            mesh.Dispose();
        }
        _meshCache.Clear();
        _props.Clear();
    }
}