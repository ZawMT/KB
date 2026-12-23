# Q & A

- [inheritdoc tag](#inheritdoc-tag)
- [pragma warning 612 and 618](#pragma-warning-612-and-618)

## inheritdoc tag
What is the meaning of this tag: inheritdoc?
It is a documentation comment. It means "use the description from the method I'm overriding".
```
    public interface IJobService
    {
        /// <summary>Returns all job applications, newest first.</summary>
        Task<List<JobApplication>> GetAllAsync();
    }

    public class JobService : IJobService
    {
        /// <inheritdoc />
        public Task<List<JobApplication>> GetAllAsync() { ... }
    }
```

Hovering over `JobService.GetAllAsync` then shows the interface's description. To actually produce documentation, add `<GenerateDocumentationFile>true</GenerateDocumentationFile>` to your `.csproj`. Then the comments can also appear in your API's OpenAPI description.

## pragma warning 612 and 618
What is this pragma disabling: #pragma warning disable 612, 618?
It switches off two compiler warnings about obsolete code:

612: you used something marked [Obsolete].
618: the same, when the [Obsolete] attribute also carries a message, like "use X instead".

The generated files call EF's own model-building methods. When a newer EF version marks one of those obsolete, old migrations would start warning on every build. The pragma heads that off.