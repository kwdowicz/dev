# Configuration
$outputFile = "Project_Context.txt"
$targetDir = Get-Location
$patterns = @("*.yaml", "*.cs", "Dockerfile")

# Clear existing output file if it exists
if (Test-Path $outputFile) { Remove-Item $outputFile }

Write-Host "Searching for files in: $targetDir"
Write-Host "Patterns: $($patterns -join ', ')"

# Find files recursively
$files = Get-ChildItem -Path $targetDir -Recurse -Include $patterns

if ($files.Count -eq 0) {
    Write-Warning "No files found matching the criteria."
    exit
}

# Process each file
foreach ($file in $files) {
    # 1. Skip the output file itself
    if ($file.Name -eq $outputFile) { continue }

    # 2. Skip files inside 'bin' or 'obj' directories
    # We check if the full path contains \bin\ or \obj\
    if ($file.FullName -match "\\bin\\" -or $file.FullName -match "\\obj\\") { 
        continue 
    }

    $header = @"
==============================================================================
FILE NAME: $($file.Name)
FILE PATH: $($file.FullName)
==============================================================================
"@

    # Append Header
    Add-Content -Path $outputFile -Value $header

    # Append Content
    try {
        $content = Get-Content -Path $file.FullName -Raw
        Add-Content -Path $outputFile -Value $content
        # Add a couple of newlines for separation
        Add-Content -Path $outputFile -Value "`n`n"
    }
    catch {
        Add-Content -Path $outputFile -Value "[Error reading file content]"
    }

    Write-Host "Processed: $($file.Name)"
}

Write-Host "Done! Output saved to '$outputFile'"