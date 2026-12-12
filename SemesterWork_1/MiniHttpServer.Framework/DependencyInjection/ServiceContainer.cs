namespace MiniHttpServer.Framework.DependencyInjection;

public class ServiceContainer
{
    private readonly Dictionary<Type, Func<object>> controllerFactories = new Dictionary<Type, Func<object>>();

    // Program заранее указывает, как создать каждый контроллер и что передать в его конструктор.
    public void Register<TController>(Func<TController> factory) where TController : class
    {
        controllerFactories[typeof(TController)] = factory;
    }

    public object CreateController(Type controllerType)
    {
        if (!controllerFactories.TryGetValue(controllerType, out Func<object>? factory))
        {
            throw new InvalidOperationException($"Нет фабрики для контроллера {controllerType.Name}");
        }

        // Для запроса нужен свой контроллер: он хранит контекст и текущего пользователя.
        return factory();
    }
}
