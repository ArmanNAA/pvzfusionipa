using System;
using System.Collections.Generic;

public sealed class SparseAssetMap<T>
{
	private readonly Dictionary<int, T> values = new Dictionary<int, T>();
	private readonly Dictionary<int, (string path, bool core)> paths = new Dictionary<int, (string, bool)>();
	private readonly Dictionary<int, T> coreAssets = new Dictionary<int, T>();
	private readonly Dictionary<int, T> modeAssets = new Dictionary<int, T>();
	private readonly Func<string, T> load;

	public SparseAssetMap(Func<string, T> load = null)
	{
		this.load = load;
	}

	public T this[int id]
	{
		get => TryGetValue(id, out T value) ? value : default;
		set
		{
			if (id >= 0)
			{
				values[id] = value;
				coreAssets.Remove(id);
				modeAssets.Remove(id);
			}
		}
	}

	public bool TryGetValue(int id, out T value)
	{
		if (values.TryGetValue(id, out value))
		{
			return true;
		}
		if (!paths.TryGetValue(id, out var registration))
		{
			value = default;
			return false;
		}

		var cache = registration.core ? coreAssets : modeAssets;
		if (!cache.TryGetValue(id, out value))
		{
			value = load(registration.path);
			cache[id] = value;
		}

		return value is UnityEngine.Object asset ? asset != null : !ReferenceEquals(value, null);
	}

	public void RegisterPath(int id, string path, bool core = false)
	{
		if (load == null)
		{
			throw new InvalidOperationException("This registry has no resource loader.");
		}
		if (id < 0 || string.IsNullOrEmpty(path))
		{
			throw new ArgumentException("A resource path needs a nonnegative ID and a path.");
		}

		if (paths.TryGetValue(id, out var registration) && registration == (path, core))
		{
			return;
		}
		paths[id] = (path, core);
		coreAssets.Remove(id);
		modeAssets.Remove(id);
	}

	public List<int> GetRegisteredIds()
	{
		var ids = new List<int>(paths.Keys);
		foreach (int id in values.Keys)
		{
			if (!paths.ContainsKey(id))
			{
				ids.Add(id);
			}
		}
		ids.Sort();
		return ids;
	}

	public bool EvictModeAssets()
	{
		if (modeAssets.Count == 0)
		{
			return false;
		}
		modeAssets.Clear();
		return true;
	}

	public void Clear()
	{
		values.Clear();
		paths.Clear();
		coreAssets.Clear();
		modeAssets.Clear();
	}
}
