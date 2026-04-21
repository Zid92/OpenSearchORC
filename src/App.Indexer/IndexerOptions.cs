namespace App.Indexer;

public sealed class IndexerOptions
{
    public int EventsCount { get; set; } = 800;
    public int ProductsCount { get; set; } = 1_500;
    public int DocumentsCount { get; set; } = 500;
    public int EmbeddingDimensions { get; set; } = 768;
    public string PdfStoragePath { get; set; } = "storage/pdfs";
    public string OllamaModel { get; set; } = "gemma3:4b";
    public string EmbeddingModel { get; set; } = "nomic-embed-text";
    public string OpenSearchBaseUrl { get; set; } = "http://localhost:9200";
}
