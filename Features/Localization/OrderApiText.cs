namespace DotnetCodeMaturityLab.Features.Localization;

/// <summary>HTTP contract messages shared by the order endpoints in both supported languages.</summary>
public static class OrderApiText
{
    public static readonly LocalizedText InvalidIdempotencyKey = new(
        "Provide one printable ASCII key with 1 to 128 characters.",
        "Proporciona una sola llave ASCII imprimible de 1 a 128 caracteres.");

    public static readonly LocalizedText IdempotencyConflictTitle = new(
        "Idempotency key conflict", "Conflicto de llave de idempotencia");

    public static readonly LocalizedText IdempotencyConflictDetail = new(
        "This key was already used for a different order request.",
        "Esta llave ya se usó con una solicitud de orden diferente.");

    public static readonly LocalizedText InvalidQuantityOrRevision = new(
        "Provide a positive quantity and expected revision within the supported range.",
        "Proporciona una cantidad positiva y una revisión esperada dentro del rango admitido.");

    public static readonly LocalizedText RevisionConflictTitle = new(
        "Order revision conflict", "Conflicto de revisión de la orden");

    public static readonly LocalizedText RevisionConflictDetail = new(
        "Reload the order and decide whether to apply this change to its current revision.",
        "Vuelve a cargar la orden y decide si aplicar el cambio a su revisión actual.");
}
