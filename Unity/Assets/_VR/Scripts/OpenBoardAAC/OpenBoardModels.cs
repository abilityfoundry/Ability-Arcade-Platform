// OpenBoardModels.cs

using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Represents a full board loaded from an .obf JSON file.
/// </summary>
[Serializable]
public class OpenBoard
{
    public string format;
    public OpenBoardLicense license;

    public List<OpenBoardButton> buttons;
    public OpenBoardGrid grid;
    public List<OpenBoardImage> images;
    public List<OpenBoardSound> sounds;

    public string id;
    public string locale;
    public string name;
    public string default_layout;
    public string background;
    public string url;
    public string data_url;
    public string label_locale;
    public string vocalization_locale;
    public string description_html;
    public string ext_coughdrop_image_url;
    public ExtCoughdropSettings ext_coughdrop_settings;
}

/// <summary>
/// Represents a single button entry in the board JSON.
/// </summary>
[Serializable]
public class OpenBoardButton
{
    public string id;
    public string label;

    // Optional action string (e.g., "+q", ":shift", etc.)
    public string action;

    public string border_color;
    public string background_color;

    // Optional nested board information (for load_board)
    public OpenBoardLoad load_board;

    public bool ext_coughdrop_add_vocalization;
    public bool ext_coughdrop_hide_label;
    public string ext_coughdrop_part_of_speech;
    public string image_id;
    public bool hidden;
}

/// <summary>
/// Represents the "load_board" object when a button links to another board.
/// </summary>
[Serializable]
public class OpenBoardLoad
{
    public string id;
    public string url;
    
    // JSON key is "data_url"
    public string data_url;
    
    // Relative path to the nested .obf file
    public string path;
}

/// <summary>
/// Represents the grid configuration for button layout.
/// </summary>
[Serializable]
public class OpenBoardGrid
{
    public int rows;
    public int columns;

    // Two-dimensional array defining button IDs by row and column.
    // We use string here; JSON may contain numbers or strings, but we convert all to string.
    public List<List<string>> order;
}

/// <summary>
/// Represents an image resource available to the board.
/// </summary>
[Serializable]
public class OpenBoardImage
{
    public string id;
    public int width;
    public int height;
    public bool @protected;

    // Relative path to the image file inside the "images" folder
    public string path;

    public string url;
    
    // JSON key is "data_url"
    public string data_url;

    public string content_type;
    public OpenBoardLicense license;
}

/// <summary>
/// Represents a sound resource available to the board.
/// </summary>
[Serializable]
public class OpenBoardSound
{
    public string id;
    public string path;
    public string url;
}

/// <summary>
/// Represents license metadata for boards, images, or other resources.
/// </summary>
[Serializable]
public class OpenBoardLicense
{
    public string type;
    public string copyright_notice_url;
    public string author_name;
    public string author_url;
    public string source_url;
    public bool uneditable;
}

/// <summary>
/// Represents extended CoughDrop-specific settings at the board level.
/// </summary>
[Serializable]
public class ExtCoughdropSettings
{
    public bool @private;
    public string key;
    public bool word_suggestions;
    public bool @protected;
    public bool home_board;
    public List<string> categories;
    public bool? text_only;
    public bool hide_empty;
}

/// <summary>
/// Represents a minimal manifest file with root board reference.
/// </summary>
[Serializable]
public class OpenBoardManifest
{
    public string format;
    public string root;
}
