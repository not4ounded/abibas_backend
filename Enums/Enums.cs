namespace abibas_back.Enums
{
    public enum Category
    {
        AllClothes,
        Outerwear,
        Underwear,
        ShortsAndTights,
        Accessories
    }

    public enum SizeItem
    {
        XS,
        S,
        M,
        L,
        XL,
        XXL
    }

    public enum ColorItem
    {
        Black,
        White,
        Gray,
    }

    public enum Types
    {
        Running,
        Daily,
        Thermo
    }

    public enum Tag
    {
        New,
        Bestseller,
        Light
    }
    
    public enum DeliveryType
    {
        Basic,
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
