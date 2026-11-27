namespace Shared.Errors;

internal static class ProblemTitles
{
    public static string For(int statusCode) => statusCode switch
    {
        400 => "Ошибка запроса",
        401 => "Не авторизован",
        403 => "Доступ запрещён",
        404 => "Не найдено",
        409 => "Конфликт",
        >= 500 => "Внутренняя ошибка сервера",
        _ => "Ошибка запроса"
    };
}
