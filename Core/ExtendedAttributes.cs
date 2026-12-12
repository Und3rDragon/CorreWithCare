using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CorreWithCare.Core;

public static class ExtendedAttributes
{
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
    public class Load : Attribute
    {
    }

    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
    public class Unload : Attribute
    {
    }

    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
    public class SelectLoad : Attribute
    {
    }

    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
    public class SelectUnload : Attribute
    {
    }

    [AttributeUsage(AttributeTargets.All)]
    public class Credits : Attribute
    {
        public Credits(params object[] info) { }
    }

    [AttributeUsage(AttributeTargets.All)]
    public class Note : Attribute
    {
        public Note(params object[] info) { }
    }

    [AttributeUsage(AttributeTargets.All)]
    public class WorkInProgress : Attribute
    {
        public WorkInProgress(params object[] info) { }
    }

    /// <summary>
    /// Places the settings entry into a submenu, or a chain of submenus, described by the id.
    /// Every segment of the id is a dialog key, separated by '/', so "aaa/bbb" puts the entry
    /// into the "bbb" submenu which is nested in the "aaa" submenu.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Property, AllowMultiple = false)]
    public class CorreSubMenuAttribute : Attribute
    {
        public string[] Path { get; }

        public CorreSubMenuAttribute(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("CorreSubMenu id cannot be empty.", nameof(id));
            }

            Path = id.Split('/');

            foreach (string segment in Path)
            {
                if (string.IsNullOrWhiteSpace(segment))
                {
                    throw new ArgumentException($"CorreSubMenu id \"{id}\" contains an empty segment.", nameof(id));
                }
            }
        }
    }
}
