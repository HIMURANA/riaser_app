using System.Text.Json.Serialization;

namespace ProBix.Entity.Employee
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EGender
    {
        Male,
        Female,
        Other
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EReligion
    {
        Islam,
        Hinduism,
        Christianity,
        Buddhism,
        Other
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EMaritalStatus
    {
        Single,
        Married,
        Divorced,
        Widowed
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EBloodGroup
    {
        APositive,
        ANegative,
        BPositive,
        BNegative,
        ABPositive,
        ABNegative,
        OPositive,
        ONegative
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EEducationLevel
    {
        Ssc,
        HscOrDiploma,
        HonoursOrDegree,
        Masters
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EEducationBoard
    {
        Dhaka,
        Rajshahi,
        Comilla,
        Jessore,
        Chittagong,
        Barisal,
        Sylhet,
        Dinajpur,
        Mymensingh,
        Madrasah,
        Technical,
        Other
    }
}
