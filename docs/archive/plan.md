# Implementation Plan: EmojiFolderIcon

## Overview
A Windows desktop application that allows users to select an emoji and apply it as the icon for any folder. Since Windows handles folder icons via `.ico` files, the app will dynamically generate these files from emoji glyphs.

## Tech Stack
- **Language**: C#
- **Framework**: .NET 8.0 / WPF (for a native Windows UI)
- **Graphics**: System.Drawing / SkiaSharp for rendering glyphs

## Core Components

### 1. Emoji Rendering Engine
- Fetch the standard system emoji font (e.g., Segoe UI Emoji).
- Render a specific emoji glyph into a high-resolution bitmap (256x256).
- Export the bitmap as a multi-resolution `.ico` file.

### 2. Icon Management
- Create a hidden storage directory in `AppData` to host generated `.ico` files.
- Maintain a mapping between folder paths and unique icon IDs.

### 3. Windows Shell Integration
- **`desktop.ini` Creation**: For every target folder, create/update a `desktop.ini` file.
- **System Attributes**: Programmatically set the folder to "Read-only" (required for Windows to respect `desktop.ini` icons).
- **Path Resolution**: Ensure the `desktop.ini` points to the absolute path of the generated icon.

## Implementation Phases

### Phase 1: Core Logic (CLI/Library)
- [ ] Implement Emoji-to-ICO converter.
- [ ] Implement Shell attribute and `desktop.ini` setter.
- [ ] Unit tests for icon generation.

### Phase 2: UI Development
- [ ] Build a searchable Emoji Gallery.
- [ ] Folder selection dialog.
- [ ] "Apply" button with success/error feedback.

### Phase 3: Polish & Distribution
- [ ] Add "Remove Icon" functionality.
- [ ] Create a setup installer (MSIX or Installer).
- [ ] Final UX/UI polish.

## Risks & Mitigations
- **Cache Issues**: Windows often caches folder icons. 
  *Mitigation*: Implement a "Refresh Cache" command or handle the attribute toggle twice to force a refresh.
- **Permissions**: Accessing system folders.
  *Mitigation*: Request administrative privileges where necessary and provide clear error messages for restricted paths.
