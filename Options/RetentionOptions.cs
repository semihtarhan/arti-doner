namespace ArtiDoner.Options;

public class RetentionOptions
{
    public const string SectionName = "Retention";

    /// <summary>Doğrulanmış siparişlerde kişisel verilerin anonimleştirilme süresi (gün).</summary>
    public int PersonalDataDays { get; set; } = 30;
}
