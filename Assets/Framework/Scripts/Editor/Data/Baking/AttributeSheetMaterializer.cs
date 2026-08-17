using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Cathei.BakingSheet;
using Framework.Data;
using UnityEditor;
using UnityEngine;

namespace Framework.Editor.Data.Baking
{
    public sealed class AttributeSheetMaterializer : ISheetAssetMaterializer
    {
        public string ProviderId => null; // all providers
        public int Order => 0;

        public SheetMaterializeResult Materialize(SheetContainerBase container, SheetBakeProfile profile)
        {
            if (container == null)
            {
                return SheetMaterializeResult.Fail("Container is null.");
            }

            if (profile == null)
            {
                return SheetMaterializeResult.Fail("Profile is null.");
            }

            var catalogRoot = profile.ResolveCatalogRoot();
            var sheetProps = container.GetSheetProperties();
            var binds = DiscoverBinds();
            if (binds.Count == 0)
            {
                return SheetMaterializeResult.Fail(
                    "No types with [SheetBind] found. Add [SheetBind(\"SheetName\")] on your definition SO.");
            }

            var result = SheetMaterializeResult.Ok();
            var messages = new List<string>();

            foreach (var bind in binds.OrderBy(b => b.Attribute.Order).ThenBy(b => b.Attribute.SheetName))
            {
                if (!sheetProps.TryGetValue(bind.Attribute.SheetName, out var propInfo))
                {
                    messages.Add($"[skip] sheet '{bind.Attribute.SheetName}' not on container.");
                    continue;
                }

                var sheetObj = propInfo.GetValue(container);
                if (sheetObj == null)
                {
                    messages.Add($"[skip] sheet '{bind.Attribute.SheetName}' is null.");
                    continue;
                }

                if (sheetObj is not IEnumerable rows)
                {
                    messages.Add($"[skip] sheet '{bind.Attribute.SheetName}' is not enumerable.");
                    continue;
                }

                var folder = BuildFolder(catalogRoot, bind.Attribute);
                ScriptableAssetUtility.EnsureParentFolders(folder + "/_");

                var orderedAssets = new List<ScriptableObject>();
                var seenIds = new HashSet<string>(StringComparer.Ordinal);
                var created = 0;
                var updated = 0;

                foreach (var row in rows)
                {
                    if (row == null)
                    {
                        continue;
                    }

                    var id = ReadRowId(row);
                    if (string.IsNullOrWhiteSpace(id))
                    {
                        Debug.LogWarning(
                            $"{SheetBakeConstants.LogPrefix} [{bind.Attribute.SheetName}] row with empty Id — skipped.");
                        continue;
                    }

                    if (!seenIds.Add(id))
                    {
                        Debug.LogWarning(
                            $"{SheetBakeConstants.LogPrefix} [{bind.Attribute.SheetName}] duplicate Id '{id}' — skipped.");
                        continue;
                    }

                    var filePrefix = string.IsNullOrEmpty(bind.Attribute.FilePrefix)
                        ? bind.Attribute.SheetName.TrimEnd('s') + "_"
                        : bind.Attribute.FilePrefix;
                    var assetPath = $"{folder}/{filePrefix}{SanitizeFileName(id)}.asset";

                    var asset = LoadOrCreate(bind.AssetType, assetPath, out var wasCreated);
                    ApplyRowToAsset(asset, row);
                    ScriptableAssetUtility.Save(asset);

                    if (wasCreated)
                    {
                        created++;
                    }
                    else
                    {
                        updated++;
                    }

                    result.AssetPaths.Add(assetPath);
                    orderedAssets.Add(asset);
                }

                var orphans = RemoveOrphans(folder, bind.AssetType, seenIds, result);
                result.CreatedCount += created;
                result.UpdatedCount += updated;
                result.RemovedOrphanCount += orphans;

                var catalogMsg = MaterializeCatalog(
                    bind.Attribute.SheetName,
                    catalogRoot,
                    orderedAssets,
                    result);

                messages.Add(
                    $"{bind.Attribute.SheetName} → {bind.AssetType.Name}: " +
                    $"+{created} ~{updated} orphans-{orphans}{catalogMsg}");
            }

            result.Message = string.Join(" | ", messages);
            result.Success = true;
            return result;
        }

        private static List<BindInfo> DiscoverBinds()
        {
            var list = new List<BindInfo>();
            foreach (var type in TypeCache.GetTypesWithAttribute<SheetBindAttribute>())
            {
                if (type.IsAbstract || !typeof(ScriptableObject).IsAssignableFrom(type))
                {
                    continue;
                }

                var attr = type.GetCustomAttribute<SheetBindAttribute>();
                if (attr == null || string.IsNullOrWhiteSpace(attr.SheetName))
                {
                    continue;
                }

                list.Add(new BindInfo(type, attr));
            }

            return list;
        }

        private static string BuildFolder(string catalogRoot, SheetBindAttribute attr)
        {
            var folder = string.IsNullOrWhiteSpace(attr.Folder) ? attr.SheetName : attr.Folder;
            return $"{catalogRoot.TrimEnd('/')}/{folder.Trim('/')}".Replace('\\', '/');
        }

        private static ScriptableObject LoadOrCreate(Type assetType, string assetPath, out bool created)
        {
            assetPath = assetPath.Replace('\\', '/');
            ScriptableAssetUtility.EnsureParentFolders(assetPath);

            var existing = AssetDatabase.LoadAssetAtPath(assetPath, assetType) as ScriptableObject;
            if (existing != null)
            {
                created = false;
                return existing;
            }

            var instance = ScriptableObject.CreateInstance(assetType);
            AssetDatabase.CreateAsset(instance, assetPath);
            created = true;
            return instance;
        }

        private static string ReadRowId(object row)
        {
            var prop = row.GetType().GetProperty(
                SheetBakeConstants.RowIdPropertyName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop == null)
            {
                return null;
            }

            return prop.GetValue(row)?.ToString();
        }

        private static void ApplyRowToAsset(ScriptableObject asset, object row)
        {
            var rowType = row.GetType();
            var so = new SerializedObject(asset);
            var rowProps = rowType.GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .Where(p => p.CanRead && p.GetIndexParameters().Length == 0)
                .ToList();

            var preserveNames = GetPreserveFieldNames(asset.GetType());

            foreach (var rowProp in rowProps)
            {
                var sp = FindSerializedProperty(so, rowProp.Name);
                if (sp == null)
                {
                    continue;
                }

                if (preserveNames.Contains(sp.name) || preserveNames.Contains(rowProp.Name))
                {
                    continue;
                }

                // Never clobber designer Object references (Sprite, Prefab, etc.)
                if (sp.propertyType == SerializedPropertyType.ObjectReference)
                {
                    continue;
                }

                if (!TrySetSerializedProperty(sp, rowProp.GetValue(row), rowProp.PropertyType))
                {
                    Debug.LogWarning(
                        $"{SheetBakeConstants.LogPrefix} Could not map {rowType.Name}.{rowProp.Name} → {asset.GetType().Name}.{sp.name}");
                }
            }

            // Prefer explicit id field for row Id when property named Id
            var idProp = FindSerializedProperty(so, SheetBakeConstants.RowIdPropertyName)
                         ?? FindSerializedProperty(so, SheetBakeConstants.AssetIdFieldName);
            if (idProp != null && idProp.propertyType == SerializedPropertyType.String)
            {
                var id = ReadRowId(row);
                if (!string.IsNullOrEmpty(id))
                {
                    idProp.stringValue = id;
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        private static HashSet<string> GetPreserveFieldNames(Type assetType)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            const BindingFlags flags =
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            for (var t = assetType; t != null && t != typeof(ScriptableObject); t = t.BaseType)
            {
                foreach (var field in t.GetFields(flags))
                {
                    if (field.GetCustomAttribute<SheetPreserveAttribute>() != null)
                    {
                        set.Add(field.Name);
                    }
                }
            }

            return set;
        }

        private static SerializedProperty FindSerializedProperty(SerializedObject so, string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return null;
            }

            // exact
            var sp = so.FindProperty(name);
            if (sp != null)
            {
                return sp;
            }

            // camelCase first letter
            var camel = char.ToLowerInvariant(name[0]) + name.Substring(1);
            sp = so.FindProperty(camel);
            if (sp != null)
            {
                return sp;
            }

            // PascalCase
            var pascal = char.ToUpperInvariant(name[0]) + name.Substring(1);
            sp = so.FindProperty(pascal);
            if (sp != null)
            {
                return sp;
            }

            // underscore private _name
            sp = so.FindProperty("_" + camel);
            return sp;
        }

        private static bool TrySetSerializedProperty(SerializedProperty sp, object value, Type sourceType)
        {
            if (value == null)
            {
                if (sp.propertyType == SerializedPropertyType.String)
                {
                    sp.stringValue = string.Empty;
                    return true;
                }

                if (sp.isArray && sp.propertyType != SerializedPropertyType.String)
                {
                    sp.arraySize = 0;
                    return true;
                }

                return false;
            }

            try
            {
                if (sp.isArray && sp.propertyType != SerializedPropertyType.String)
                {
                    return TrySetArrayProperty(sp, value, sourceType);
                }

                return TrySetScalarProperty(sp, value, sourceType);
            }
            catch (Exception ex)
            {
                Debug.LogWarning(
                        $"{SheetBakeConstants.LogPrefix} Set property '{sp.propertyPath}' failed: {ex.Message}");
                return false;
            }
        }

        private static bool TrySetScalarProperty(SerializedProperty sp, object value, Type sourceType)
        {
            switch (sp.propertyType)
            {
                case SerializedPropertyType.Integer:
                    sp.intValue = Convert.ToInt32(value);
                    return true;
                case SerializedPropertyType.Boolean:
                    sp.boolValue = Convert.ToBoolean(value);
                    return true;
                case SerializedPropertyType.Float:
                    sp.floatValue = Convert.ToSingle(value);
                    return true;
                case SerializedPropertyType.String:
                    sp.stringValue = Convert.ToString(value) ?? string.Empty;
                    return true;
                case SerializedPropertyType.Enum:
                    return TrySetEnum(sp, value);
                default:
                    if (sourceType == typeof(long) || sourceType == typeof(ulong))
                    {
                        sp.intValue = Convert.ToInt32(value);
                        return true;
                    }

                    if (sourceType == typeof(double) || sourceType == typeof(decimal))
                    {
                        sp.floatValue = Convert.ToSingle(value);
                        return true;
                    }

                    // Nested object / serializable class (not UnityEngine.Object)
                    if (sp.propertyType == SerializedPropertyType.Generic &&
                        !typeof(UnityEngine.Object).IsAssignableFrom(sourceType) &&
                        (sourceType.IsClass || sourceType.IsValueType) &&
                        sourceType != typeof(string) &&
                        !IsEnumerable(sourceType))
                    {
                        return TrySetObjectFields(sp, value);
                    }

                    return false;
            }
        }

        private static bool TrySetEnum(SerializedProperty sp, object value)
        {
            if (value is Enum)
            {
                var name = value.ToString();
                var byName = Array.IndexOf(sp.enumNames, name);
                if (byName >= 0)
                {
                    sp.enumValueIndex = byName;
                    return true;
                }

                sp.intValue = Convert.ToInt32(value);
                return true;
            }

            if (value is string s)
            {
                var idx = Array.IndexOf(sp.enumNames, s);
                if (idx >= 0)
                {
                    sp.enumValueIndex = idx;
                    return true;
                }

                if (int.TryParse(s, out var n))
                {
                    sp.intValue = n;
                    return true;
                }

                return false;
            }

            sp.intValue = Convert.ToInt32(value);
            return true;
        }

        private static bool TrySetArrayProperty(SerializedProperty sp, object value, Type sourceType)
        {
            // Dictionary → List<{key,value}> on SO (Unity cannot serialize Dictionary).
            if (IsDictionary(sourceType, out _, out _))
            {
                return TrySetArrayFromDictionary(sp, (IDictionary)value);
            }

            if (value is not IEnumerable enumerable || value is string)
            {
                return false;
            }

            var items = enumerable.Cast<object>().Where(x => x != null).ToList();
            sp.arraySize = items.Count;

            for (var i = 0; i < items.Count; i++)
            {
                var element = sp.GetArrayElementAtIndex(i);
                var item = items[i];
                var itemType = item.GetType();

                if (element.propertyType == SerializedPropertyType.Generic ||
                    element.hasChildren && element.propertyType != SerializedPropertyType.String)
                {
                    // List of serializable structs / classes
                    if (!TrySetObjectFields(element, item) &&
                        !TrySetScalarProperty(element, item, itemType))
                    {
                        return false;
                    }
                }
                else if (!TrySetScalarProperty(element, item, itemType))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool TrySetArrayFromDictionary(SerializedProperty sp, IDictionary dict)
        {
            if (dict == null)
            {
                sp.arraySize = 0;
                return true;
            }

            var entries = new List<DictionaryEntry>();
            foreach (DictionaryEntry entry in dict)
            {
                entries.Add(entry);
            }

            sp.arraySize = entries.Count;
            if (entries.Count == 0)
            {
                return true;
            }

            for (var i = 0; i < entries.Count; i++)
            {
                var element = sp.GetArrayElementAtIndex(i);
                if (!TryWriteDictionaryEntry(element, entries[i].Key, entries[i].Value))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool TryWriteDictionaryEntry(SerializedProperty element, object key, object value)
        {
            var children = GetDirectChildren(element).ToList();
            if (children.Count == 0)
            {
                return value != null &&
                       TrySetScalarProperty(element, value, value.GetType());
            }

            SerializedProperty keyProp = null;
            SerializedProperty valueProp = null;

            foreach (var child in children)
            {
                var n = child.name;
                if (IsKeyFieldName(n) && keyProp == null)
                {
                    keyProp = child;
                }
                else if (IsValueFieldName(n) && valueProp == null)
                {
                    valueProp = child;
                }
            }

            keyProp ??= children.FirstOrDefault(c =>
                            c.propertyType is SerializedPropertyType.Enum or SerializedPropertyType.String)
                        ?? children[0];

            valueProp ??= children.FirstOrDefault(c =>
                              !ReferenceEquals(c, keyProp) &&
                              c.propertyType is SerializedPropertyType.String
                                  or SerializedPropertyType.Integer
                                  or SerializedPropertyType.Float
                                  or SerializedPropertyType.Boolean
                                  or SerializedPropertyType.Enum)
                          ?? children.FirstOrDefault(c => !ReferenceEquals(c, keyProp));

            if (keyProp == null || valueProp == null)
            {
                return false;
            }

            if (key == null || !TrySetScalarProperty(keyProp, key, key.GetType()))
            {
                return false;
            }

            if (value == null)
            {
                if (valueProp.propertyType != SerializedPropertyType.String)
                {
                    return false;
                }

                valueProp.stringValue = string.Empty;
                return true;
            }

            return TrySetScalarProperty(valueProp, value, value.GetType());
        }

        private static bool IsKeyFieldName(string name)
        {
            return name.Equals("key", StringComparison.OrdinalIgnoreCase) ||
                   name.Equals("situation", StringComparison.OrdinalIgnoreCase) ||
                   name.Equals(SheetBakeConstants.AssetIdFieldName, StringComparison.OrdinalIgnoreCase) ||
                   name.Equals("type", StringComparison.OrdinalIgnoreCase) ||
                   name.EndsWith("Key", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsValueFieldName(string name)
        {
            return name.Equals("value", StringComparison.OrdinalIgnoreCase) ||
                   name.Equals("text", StringComparison.OrdinalIgnoreCase) ||
                   name.Equals("amount", StringComparison.OrdinalIgnoreCase) ||
                   name.Equals("count", StringComparison.OrdinalIgnoreCase) ||
                   name.EndsWith("Value", StringComparison.OrdinalIgnoreCase) ||
                   name.EndsWith("Text", StringComparison.OrdinalIgnoreCase);
        }

        private static bool TrySetObjectFields(SerializedProperty root, object source)
        {
            if (source == null)
            {
                return false;
            }

            var sourceType = source.GetType();
            var props = sourceType.GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .Where(p => p.CanRead && p.GetIndexParameters().Length == 0)
                .ToList();
            var fields = sourceType.GetFields(BindingFlags.Instance | BindingFlags.Public);

            var any = false;

            foreach (var child in GetDirectChildren(root))
            {
                object srcVal = null;
                Type srcValType = null;

                var prop = props.FirstOrDefault(p =>
                    string.Equals(p.Name, child.name, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(ToCamel(p.Name), child.name, StringComparison.OrdinalIgnoreCase));
                if (prop != null)
                {
                    srcVal = prop.GetValue(source);
                    srcValType = prop.PropertyType;
                }
                else
                {
                    var field = fields.FirstOrDefault(f =>
                        string.Equals(f.Name, child.name, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(ToCamel(f.Name), child.name, StringComparison.OrdinalIgnoreCase));
                    if (field != null)
                    {
                        srcVal = field.GetValue(source);
                        srcValType = field.FieldType;
                    }
                }

                if (srcValType == null)
                {
                    continue;
                }

                if (child.isArray && child.propertyType != SerializedPropertyType.String)
                {
                    if (TrySetArrayProperty(child, srcVal, srcValType))
                    {
                        any = true;
                    }

                    continue;
                }

                if (srcVal == null)
                {
                    if (child.propertyType == SerializedPropertyType.String)
                    {
                        child.stringValue = string.Empty;
                        any = true;
                    }

                    continue;
                }

                if (child.propertyType == SerializedPropertyType.Generic &&
                    !IsEnumerable(srcValType) &&
                    srcValType != typeof(string))
                {
                    if (TrySetObjectFields(child, srcVal))
                    {
                        any = true;
                    }

                    continue;
                }

                if (TrySetScalarProperty(child, srcVal, srcValType))
                {
                    any = true;
                }
            }

            return any;
        }

        private static IEnumerable<SerializedProperty> GetDirectChildren(SerializedProperty parent)
        {
            if (parent == null)
            {
                yield break;
            }

            if (!parent.hasChildren)
            {
                yield break;
            }

            var depth = parent.depth;
            var copy = parent.Copy();
            var end = parent.GetEndProperty();
            var enter = true;
            while (copy.NextVisible(enter) && !SerializedProperty.EqualContents(copy, end))
            {
                enter = false;
                if (copy.depth == depth + 1)
                {
                    yield return copy.Copy();
                }
            }
        }

        private static bool IsDictionary(Type type, out Type keyType, out Type valueType)
        {
            keyType = null;
            valueType = null;
            if (type == null)
            {
                return false;
            }

            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Dictionary<,>))
            {
                var args = type.GetGenericArguments();
                keyType = args[0];
                valueType = args[1];
                return true;
            }

            foreach (var iface in type.GetInterfaces())
            {
                if (iface.IsGenericType && iface.GetGenericTypeDefinition() == typeof(IDictionary<,>))
                {
                    var args = iface.GetGenericArguments();
                    keyType = args[0];
                    valueType = args[1];
                    return true;
                }
            }

            return typeof(IDictionary).IsAssignableFrom(type);
        }

        private static bool IsEnumerable(Type type)
        {
            if (type == null || type == typeof(string))
            {
                return false;
            }

            return typeof(IEnumerable).IsAssignableFrom(type);
        }

        private static string ToCamel(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return name;
            }

            return char.ToLowerInvariant(name[0]) + name.Substring(1);
        }

        private static string MaterializeCatalog(
            string sheetName,
            string catalogRoot,
            List<ScriptableObject> items,
            SheetMaterializeResult result)
        {
            Type catalogType = null;
            SheetCatalogBindAttribute catalogAttr = null;

            foreach (var type in TypeCache.GetTypesWithAttribute<SheetCatalogBindAttribute>())
            {
                if (type.IsAbstract || !typeof(ScriptableObject).IsAssignableFrom(type))
                {
                    continue;
                }

                var attr = type.GetCustomAttribute<SheetCatalogBindAttribute>();
                if (attr == null ||
                    !string.Equals(attr.SheetName, sheetName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                catalogType = type;
                catalogAttr = attr;
                break;
            }

            if (catalogType == null || catalogAttr == null)
            {
                return string.Empty;
            }

            var path = ResolveCatalogPath(catalogRoot, catalogAttr, sheetName);
            var catalog = LoadOrCreate(catalogType, path, out var created);
            if (!SetCatalogList(catalog, items, catalogAttr.ListField))
            {
                Debug.LogWarning(
                    $"{SheetBakeConstants.LogPrefix} Catalog {catalogType.Name}: could not set list field " +
                    $"(ListField='{catalogAttr.ListField}').");
                return " catalog=FAIL";
            }

            ScriptableAssetUtility.Save(catalog);
            result.AssetPaths.Add(path);
            if (created)
            {
                result.CreatedCount++;
            }
            else
            {
                result.UpdatedCount++;
            }

            return $" catalog={path}({items.Count})";
        }

        private static string ResolveCatalogPath(
            string catalogRoot,
            SheetCatalogBindAttribute attr,
            string sheetName)
        {
            var relative = string.IsNullOrWhiteSpace(attr.AssetPath)
                ? $"{sheetName}Catalog.asset"
                : attr.AssetPath.Replace('\\', '/');

            if (relative.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
            {
                return relative;
            }

            return $"{catalogRoot.TrimEnd('/')}/{relative.TrimStart('/')}";
        }

        private static bool SetCatalogList(
            ScriptableObject catalog,
            List<ScriptableObject> items,
            string listFieldName)
        {
            var so = new SerializedObject(catalog);
            SerializedProperty listProp = null;

            if (!string.IsNullOrWhiteSpace(listFieldName))
            {
                listProp = so.FindProperty(listFieldName);
            }

            if (listProp == null || !listProp.isArray)
            {
                // first array-like property that holds object refs
                var iterator = so.GetIterator();
                var enter = true;
                while (iterator.NextVisible(enter))
                {
                    enter = false;
                    if (iterator.name == SheetBakeConstants.UnityScriptPropertyName)
                    {
                        continue;
                    }

                    if (iterator.isArray &&
                        iterator.propertyType != SerializedPropertyType.String)
                    {
                        listProp = iterator.Copy();
                        break;
                    }
                }
            }

            if (listProp == null || !listProp.isArray)
            {
                return false;
            }

            listProp.arraySize = items.Count;
            for (var i = 0; i < items.Count; i++)
            {
                listProp.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
            return true;
        }

        private static int RemoveOrphans(
            string folder,
            Type assetType,
            HashSet<string> keepIds,
            SheetMaterializeResult result)
        {
            if (!AssetDatabase.IsValidFolder(folder))
            {
                return 0;
            }

            var guids = AssetDatabase.FindAssets($"t:{assetType.Name}", new[] { folder });
            var removed = 0;
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath(path, assetType) as ScriptableObject;
                if (asset == null)
                {
                    continue;
                }

                var id = ReadAssetId(asset);
                if (string.IsNullOrEmpty(id))
                {
                    var file = Path.GetFileNameWithoutExtension(path);
                    var idx = file.IndexOf('_');
                    id = idx >= 0 && idx < file.Length - 1 ? file.Substring(idx + 1) : file;
                }

                if (keepIds.Contains(id))
                {
                    continue;
                }

                if (AssetDatabase.DeleteAsset(path))
                {
                    removed++;
                    result.AssetPaths.Add($"deleted:{path}");
                }
            }

            return removed;
        }

        private static string ReadAssetId(ScriptableObject asset)
        {
            var so = new SerializedObject(asset);
            var idProp = FindSerializedProperty(so, SheetBakeConstants.AssetIdFieldName)
                         ?? FindSerializedProperty(so, SheetBakeConstants.RowIdPropertyName);
            return idProp is { propertyType: SerializedPropertyType.String }
                ? idProp.stringValue
                : null;
        }

        private static string SanitizeFileName(string id)
        {
            var invalid = Path.GetInvalidFileNameChars();
            var chars = id.Select(c => invalid.Contains(c) ? '_' : c).ToArray();
            return new string(chars);
        }

        private sealed class BindInfo
        {
            public Type AssetType { get; }
            public SheetBindAttribute Attribute { get; }

            public BindInfo(Type assetType, SheetBindAttribute attribute)
            {
                AssetType = assetType;
                Attribute = attribute;
            }
        }
    }
}
