namespace MiniHttpServer.ORM;

public static class OrmExtensions
{
    public static async Task<IReadOnlyDictionary<int, TRelated>> LoadRelatedByIdsAsync<TRelated>(
        this IOrmContext orm,
        string table,
        IReadOnlyCollection<int> ids,
        CancellationToken cancellationToken = default)
        where TRelated : class, new()
    {
        var byId = new Dictionary<int, TRelated>();
        if (ids.Count == 0)
        {
            return byId;
        }

        IReadOnlyList<TRelated> entities = await orm.GetByIdsAsync<TRelated>(table, ids, cancellationToken);
        // Для разных таблиц ORM находит одноимённое свойство Id у модели.
        var idProperty = typeof(TRelated).GetProperty("Id");
        if (idProperty == null)
        {
            throw new ArgumentException($"У типа {typeof(TRelated).Name} нет свойства Id");
        }

        foreach (TRelated entity in entities)
        {
            int id = Convert.ToInt32(idProperty.GetValue(entity));
            byId[id] = entity;
        }

        return byId;
    }

    public static async Task<IReadOnlyList<T>> IncludeAsync<T, TRelated>(
        this IOrmContext orm,
        IReadOnlyList<T> items,
        string relatedTable,
        Func<T, int?> foreignKey,
        Action<T, TRelated?> setRelated,
        CancellationToken cancellationToken = default)
        where TRelated : class, new()
    {
        // Собираем уникальные внешние ключи, чтобы загрузить связанные строки одним запросом.
        var ids = new List<int>();
        var seenIds = new HashSet<int>();
        foreach (T item in items)
        {
            int? id = foreignKey(item);
            if (id.HasValue && seenIds.Add(id.Value))
            {
                ids.Add(id.Value);
            }
        }

        if (ids.Count == 0)
        {
            foreach (T item in items)
            {
                setRelated(item, null);
            }

            return items;
        }

        IReadOnlyDictionary<int, TRelated> byId =
            await orm.LoadRelatedByIdsAsync<TRelated>(relatedTable, ids, cancellationToken);

        foreach (T item in items)
        {
            int? id = foreignKey(item);
            TRelated? relatedEntity = null;
            if (id.HasValue)
            {
                byId.TryGetValue(id.Value, out relatedEntity);
            }

            setRelated(item, relatedEntity);
        }

        return items;
    }

    public static async Task<T?> IncludeOneAsync<T, TRelated>(
        this IOrmContext orm,
        T? item,
        string relatedTable,
        Func<T, int?> foreignKey,
        Action<T, TRelated?> setRelated,
        CancellationToken cancellationToken = default)
        where T : class
        where TRelated : class, new()
    {
        if (item == null)
        {
            return null;
        }

        await orm.IncludeAsync(new[] { item }, relatedTable, foreignKey, setRelated, cancellationToken);
        return item;
    }
}
