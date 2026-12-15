# Dependencies and licenses

FileFlow currently uses only Microsoft .NET and Windows platform components:

- .NET 10 Windows Desktop Runtime — distributed inside the self-contained portable build under the applicable Microsoft .NET terms.
- WPF/WIC image codecs supplied by Windows/.NET for PNG, JPEG, BMP, and TIFF.
- `System.IO.Compression` for ZIP creation.
- Win32 notification-area and window-composition APIs supplied by Windows.

Optional Office engines are detected at runtime and are never loaded while FileFlow is idle:

- Microsoft Word: DOC/DOCX to PDF and DOCX to TXT/HTML.
- Microsoft PowerPoint: PPT/PPTX to PDF and slides to PNG/JPG.
- Microsoft Excel: XLS/XLSX to PDF.
- LibreOffice `soffice.exe`: optional offline fallback for DOC/DOCX, PPT/PPTX, and XLS/XLSX conversions to supported document/PDF formats. It may preserve complex layouts less accurately than the native Microsoft application.

Microsoft Office and LibreOffice are not bundled or redistributed. Install either suite normally, then restart FileFlow. LibreOffice is detected from its standard Program Files location or `PATH`. Office files are opened read-only, macros are disabled for automation, and engines start only for a requested conversion.

PDF-to-editable-DOCX is not currently enabled: no reliable unattended local engine was found in the verified environment. Microsoft Word PDF reflow can require an interactive confirmation and is not treated as a safe background engine. Complex PDFs, scans, and unusual layouts may also require OCR or a dedicated third-party converter.

No file is uploaded and no cloud conversion service is used. This release does not bundle Microsoft Office, LibreOffice, FFmpeg, a general PDF engine, or a WEBP codec. It does not claim RAR or 7z support. Office/PDF export size targets are best-effort optimization hints only; an exact size is never promised.

The FileFlow icon is an original generated asset created for this project. It does not reuse Tangerine artwork.
