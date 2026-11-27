using System;
using System.Collections.Generic;
using System.Reflection;

namespace SkyForceAccess
{
    /// <summary>Reflexions-Helfer fuer private Felder, Methoden und statische Ereignisse des Spiels.</summary>
    internal static class R
    {
        private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        private static readonly Dictionary<Type, Dictionary<string, FieldInfo>> Fields = new Dictionary<Type, Dictionary<string, FieldInfo>>();
        private static readonly Dictionary<Type, Dictionary<string, PropertyInfo>> Props = new Dictionary<Type, Dictionary<string, PropertyInfo>>();
        private static readonly Dictionary<string, MethodInfo> Methods = new Dictionary<string, MethodInfo>();
        private static readonly HashSet<string> Missing = new HashSet<string>();

        public static FieldInfo Field(Type t, string name)
        {
            if (t == null) return null;
            Dictionary<string, FieldInfo> byName;
            if (!Fields.TryGetValue(t, out byName))
            {
                byName = new Dictionary<string, FieldInfo>();
                Fields[t] = byName;
            }
            FieldInfo f;
            if (byName.TryGetValue(name, out f)) return f;
            Type cur = t;
            while (cur != null && f == null)
            {
                f = cur.GetField(name, All | BindingFlags.DeclaredOnly);
                cur = cur.BaseType;
            }
            byName[name] = f;
            return f;
        }

        public static PropertyInfo Prop(Type t, string name)
        {
            if (t == null) return null;
            Dictionary<string, PropertyInfo> byName;
            if (!Props.TryGetValue(t, out byName))
            {
                byName = new Dictionary<string, PropertyInfo>();
                Props[t] = byName;
            }
            PropertyInfo p;
            if (byName.TryGetValue(name, out p)) return p;
            Type cur = t;
            while (cur != null && p == null)
            {
                try { p = cur.GetProperty(name, All | BindingFlags.DeclaredOnly); }
                catch (AmbiguousMatchException) { p = null; }
                cur = cur.BaseType;
            }
            byName[name] = p;
            return p;
        }

        public static MethodInfo Method(Type t, string name, int argCount)
        {
            if (t == null) return null;
            string key = t.FullName + "." + name + "/" + argCount;
            MethodInfo m;
            if (Methods.TryGetValue(key, out m)) return m;
            Type cur = t;
            while (cur != null && m == null)
            {
                foreach (MethodInfo mi in cur.GetMethods(All | BindingFlags.DeclaredOnly))
                {
                    if (mi.Name == name && mi.GetParameters().Length == argCount)
                    {
                        m = mi;
                        break;
                    }
                }
                cur = cur.BaseType;
            }
            Methods[key] = m;
            if (m == null) Report("Methode " + key);
            return m;
        }

        private static void Report(string what)
        {
            if (Missing.Add(what)) Log.Write("Nicht gefunden: " + what);
        }

        public static object Get(object o, string name)
        {
            if (o == null) return null;
            try
            {
                Type t = o.GetType();
                FieldInfo f = Field(t, name);
                if (f != null) return f.GetValue(o);
                PropertyInfo p = Prop(t, name);
                if (p != null) return p.GetValue(o, null);
                Report("Feld oder Eigenschaft " + t.Name + "." + name);
            }
            catch (Exception ex)
            {
                Report("Lesefehler " + name + ": " + ex.Message);
            }
            return null;
        }

        public static T Get<T>(object o, string name, T fallback)
        {
            object v = Get(o, name);
            if (v is T) return (T)v;
            return fallback;
        }

        public static object GetStatic(Type t, string name)
        {
            try
            {
                FieldInfo f = Field(t, name);
                if (f != null) return f.GetValue(null);
                PropertyInfo p = Prop(t, name);
                if (p != null) return p.GetValue(null, null);
                Report("Statisches Feld " + t.Name + "." + name);
            }
            catch (Exception ex)
            {
                Report("Lesefehler " + t + "." + name + ": " + ex.Message);
            }
            return null;
        }

        public static void Set(object o, string name, object value)
        {
            if (o == null) return;
            try
            {
                FieldInfo f = Field(o.GetType(), name);
                if (f != null) f.SetValue(o, value);
                else Report("Feld " + o.GetType().Name + "." + name);
            }
            catch (Exception ex)
            {
                Report("Schreibfehler " + name + ": " + ex.Message);
            }
        }

        public static object Call(object o, string name, params object[] args)
        {
            if (o == null) return null;
            try
            {
                MethodInfo m = Method(o.GetType(), name, args == null ? 0 : args.Length);
                if (m != null) return m.Invoke(o, args);
            }
            catch (Exception ex)
            {
                Report("Aufruf " + name + ": " + (ex.InnerException != null ? ex.InnerException.Message : ex.Message));
            }
            return null;
        }

        /// <summary>
        /// Haengt einen Handler an ein statisches Ereignis-Feld (z. B. "EventCollected").
        /// Der Delegattyp muss genau dem Feldtyp entsprechen. Gibt true zurueck, wenn der Handler dranhaengt.
        /// </summary>
        public static bool HookStatic(Type t, string field, Delegate handler)
        {
            try
            {
                FieldInfo f = Field(t, field);
                if (f == null || !f.IsStatic)
                {
                    Report("Ereignis " + t.Name + "." + field);
                    return false;
                }
                Delegate cur = f.GetValue(null) as Delegate;
                if (cur != null)
                {
                    foreach (Delegate d in cur.GetInvocationList())
                    {
                        if (d.Method == handler.Method && d.Target == handler.Target) return true;
                    }
                }
                if (f.FieldType != handler.GetType())
                {
                    Report("Ereignistyp passt nicht: " + t.Name + "." + field + " ist " + f.FieldType);
                    return false;
                }
                f.SetValue(null, Delegate.Combine(cur, handler));
                return true;
            }
            catch (Exception ex)
            {
                Report("Ereignis " + t.Name + "." + field + ": " + ex.Message);
                return false;
            }
        }
    }
}
