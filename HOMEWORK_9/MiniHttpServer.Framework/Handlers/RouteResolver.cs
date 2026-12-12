using System.Reflection;
using ServerOris.Framework.Attributes;

namespace ServerOris.Framework.Handlers;

internal static class RouteResolver
{
    public static Type? FindController(Assembly assembly, string controllerRoute)
    {
        foreach (Type type in assembly.GetTypes())
        {
            if (type.GetCustomAttribute<HttpControllerAttribute>()?.Route == controllerRoute)
            {
                return type;
            }
        }
        return null;
    }

    public static MethodInfo? FindMethod(Type controller, string methodRoute, string verb)
    {
        foreach (MethodInfo method in controller.GetMethods())
        {
            string? route = null;
            if (verb == "GET")
            {
                route = method.GetCustomAttribute<GetAttribute>()?.Route;
            }
            else if (verb == "POST")
            {
                route = method.GetCustomAttribute<PostAttribute>()?.Route;
            }
            if (route == methodRoute)
            {
                return method;
            }
        }
        return null;
    }
}
