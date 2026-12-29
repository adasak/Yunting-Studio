using System;

namespace Yunting.Core
{
    // Shared wire types. Public fields keep Unity's JsonUtility and a vanilla .NET host compatible.
    [Serializable]
    public sealed class House
    {
        public int version;
        public Floor[] floors;
        public Model[] models;
        public Item[] items;
        public Door[] doors;
        public Block[] blocks;
        public Part[] parts;
    }

    [Serializable]
    public sealed class Floor
    {
        public int floor;
        public string name;
        public float y, top, minX, maxX, minZ, maxZ;
        internal Floor Copy() { return (Floor)MemberwiseClone(); }
    }

    [Serializable]
    public sealed class Model
    {
        public string id, name, category;
        // 0: ordinary furniture, 1: a floor covering under furniture.
        public int placementLayer;
        public float w, d, h;
        internal Model Copy() { return (Model)MemberwiseClone(); }
    }

    [Serializable]
    public sealed class Item
    {
        public string id, model;
        public int floor;
        public float x, z, yaw, scale;

        public Item Copy() { return (Item)MemberwiseClone(); }
    }

    [Serializable]
    public sealed class Door
    {
        public string id, name;
        public int floor;
        // Closed at t = 0. Pivot is local (0,0). Leaf extends to (w,0).
        public float x, z, yaw, w, d, h, angle, dx, dz;
        internal Door Copy() { return (Door)MemberwiseClone(); }
    }

    [Serializable]
    public sealed class Block
    {
        public string id, name;
        public int floor;
        public float x, z, yaw, w, d, h;
        internal Block Copy() { return (Block)MemberwiseClone(); }
    }

    [Serializable]
    public sealed class Part
    {
        public string kind, @ref;
        public int floor, offset, n;
    }

    [Serializable]
    public sealed class Layout
    {
        public int version;
        public Item[] items;
    }

    [Serializable]
    public sealed class Issue
    {
        public string kind, item, other, text;
        // For a door this is a reproducible colliding pose, not the entry time.
        public float t;
    }
}
