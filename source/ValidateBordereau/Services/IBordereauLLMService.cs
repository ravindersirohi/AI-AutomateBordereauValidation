namespace ValidateBordereau.Services;

public interface IBordereauLLMService
{
    Task<BordereauResult> ValidateBordereauAsync(string csv);
}
