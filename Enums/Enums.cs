namespace abibas_back.Enums
{
    public enum Category
    {
        AllClothes = 0,
        Outerwear,
        Underwear,
        ShortsAndTights,
        Accessories
    }

    public enum SizeItem
    {
        XS = 1,
        S,
        M,
        L,
        XL,
        XXL
    }

    public enum ColorItem
    {
        Black = 1,
        White,
        Gray,
    }

    public enum Types
    {
        Running = 1,
        Daily,
        Thermo
    }

    public enum Tag
    {
        New = 1,
        Bestseller,
        Light
    }
    
    public enum DeliveryType
    {
        Standard = 1,
        Quick
    }
    
    public enum OrderStatus
    {
        InProgress,
        Delivered
    }

    public enum RoleStatus
    {
        UserRole = 0,
        AdminRole = 1
    }
}
