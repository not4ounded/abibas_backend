namespace abibas_back.Enums
{
    /// <summary>
    /// Категории одежды
    /// </summary>
    public enum Category
    {
        AllClothes = 0,
        Outerwear,
        Underwear,
        ShortsAndTights,
        Accessories
    }

    /// <summary>
    /// Буквенные размеры
    /// </summary>
    public enum SizeItem
    {
        XS = 1,
        S,
        M,
        L,
        XL,
        XXL
    }

    /// <summary>
    /// Цвета одежды
    /// </summary>
    public enum ColorItem
    {
        Black = 1,
        White,
        Gray,
    }

    /// <summary>
    /// Типы
    /// </summary>
    public enum Types
    {
        Running = 1,
        Daily,
        Thermo
    }

    /// <summary>
    /// Теги
    /// </summary>
    public enum Tag
    {
        New = 1,
        Bestseller,
        Light
    }
    
    /// <summary>
    /// Доступные типы доставки
    /// </summary>
    public enum DeliveryType
    {
        Standard = 1,
        Quick
    }
    
    /// <summary>
    /// Статусы заказов
    /// </summary>
    public enum OrderStatus
    {
        InProgress = 1,
        Delivered
    }

    /// <summary>
    /// Роли
    /// </summary>
    public enum RoleStatus
    {
        UserRole = 0,
        AdminRole = 1
    }
}
