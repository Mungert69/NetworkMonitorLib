using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace NetworkMonitor.Objects
{
    public class FrontMatter
    {
        /// <summary>
        /// The title of the blog post.
        /// </summary>
        public string title { get; set; } = "";

        /// <summary>
        /// The editorial meta description for the blog post.
        /// </summary>
        public string description { get; set; } = "";

        /// <summary>
        /// The date the blog post was created.
        /// </summary>
        public DateTime date { get; set; }

        /// <summary>
        /// The date the blog post was last substantively updated.
        /// </summary>
        public string lastmod { get; set; } = "";

        /// <summary>
        /// The author byline.
        /// </summary>
        public string author { get; set; } = "";

        /// <summary>
        /// Versions or platforms the post was tested against.
        /// </summary>
        public string testedWith { get; set; } = "";

        /// <summary>
        /// Authoritative source URLs used by the post.
        /// </summary>
        public string[] sources { get; set; } = Array.Empty<string>();

        /// <summary>
        /// The image URL for the blog post.
        /// </summary>
        public string image { get; set; } = "";

        /// <summary>
        /// The categories for the blog post.
        /// </summary>
        public string[] categories { get; set; } = Array.Empty<string>();

        /// <summary>
        /// Whether the blog post is featured.
        /// </summary>
        public bool featured { get; set; }

        /// <summary>
        /// Whether the blog post is a draft.
        /// </summary>
        public bool draft { get; set; }

        /// <summary>
        /// The list of questions QnA for the blog post.
        /// </summary>
        public string[] questions { get; set; } = Array.Empty<string>();

        /// <summary>
        /// The list of answers QnA for the blog post.
        /// </summary>
        public string[] answers { get; set; } = Array.Empty<string>();
    }
    public class JsonBlogPost
    {
        public JsonBlogPost() { }
        public FrontMatter frontmatter { get; set; } = new FrontMatter();
        public string content { get; set; } = "";
        public string slug { get; set; } = "";
    }
}