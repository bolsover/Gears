using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Markdig;

namespace Bolsover.Gears.Gui.Views
{
    public sealed class MarkdownTopic
    {
        internal MarkdownTopic(string filePath, string title)
        {
            FilePath = filePath;
            Title = title;
            Children = new List<MarkdownTopic>();
        }

        public string FilePath { get; }
        public string Title { get; }
        public IList<MarkdownTopic> Children { get; }
    }

}
