namespace TheLearningParadise.Data;

public sealed record QuizItem(string Question, string A, string B, string C, string D, string Answer, string Explanation);

/// <summary>Question bank used to give every course a full self-assessment (see AssessmentSeeder).</summary>
public static class AssessmentBank
{
    public static readonly Dictionary<string, QuizItem[]> Topics = new()
    {
        ["html"] = new[]
        {
            new QuizItem("Which HTML5 element is intended for the main navigation links?", "<aside>", "<section>", "<nav>", "<footer>", "C", "The nav element represents a section containing navigation links."),
            new QuizItem("Which element is designed to embed video content?", "<source>", "<movie>", "<media>", "<video>", "D", "The HTML5 video element embeds video media."),
            new QuizItem("Which attribute provides alternative text for an image?", "alt", "src", "caption", "title", "A", "The alt attribute describes an image for screen readers and shows when the image cannot load."),
            new QuizItem("Which element should appear once per page and hold its primary content?", "<header>", "<main>", "<article>", "<body>", "B", "The main element marks the dominant content of the page body and should be used only once."),
            new QuizItem("What is the purpose of the <label> element in a form?", "It submits the form", "It validates the typed value automatically", "It describes a form control and makes it easier to select", "It adds a border around the input", "C", "A label is linked to a control so users (and screen readers) know what the field is for, and clicking the label focuses the control."),
            new QuizItem("Which input type shows a native date picker in modern browsers?", "datetime-text", "day", "calendar", "date", "D", "Using type=\"date\" lets the browser provide a date-picking control."),
            new QuizItem("Which tag creates the highest-level heading?", "<h1>", "<h6>", "<head>", "<title>", "A", "h1 is the top heading level; h6 is the lowest."),
            new QuizItem("Which attribute stops a form from submitting until a field is filled in?", "validate", "required", "needed", "mandatory", "B", "The boolean required attribute asks the browser to block submission when the field is empty."),
            new QuizItem("Which element is best for a self-contained piece of content such as a blog post?", "<aside>", "<span>", "<article>", "<div>", "C", "The article element wraps content that makes sense on its own, such as a post or news story."),
            new QuizItem("What does <!DOCTYPE html> do?", "Links the page to a CSS file", "Loads JavaScript for the page", "Sets the page title", "Tells the browser to render the page in standards mode as HTML5", "D", "The doctype declaration prevents browsers from falling back to quirks mode."),
        },
        ["css"] = new[]
        {
            new QuizItem("Which CSS layout system is designed for two-dimensional layouts?", "Inline", "Float", "Grid", "Position", "C", "CSS Grid handles rows and columns together."),
            new QuizItem("What does a media query commonly support?", "Password hashing", "Server routing", "Database storage", "Responsive design", "D", "Media queries let styles respond to viewport and device conditions."),
            new QuizItem("In the box model, which part sits between the content and the border?", "Padding", "Outline", "Gap", "Margin", "A", "Padding is the space inside the border around the content; margin is outside it."),
            new QuizItem("Which Flexbox property aligns items along the main axis?", "flex-wrap", "justify-content", "align-items", "z-index", "B", "justify-content distributes items along the main axis; align-items works on the cross axis."),
            new QuizItem("Which selector targets the element with id=\"menu\"?", "*menu", ".menu", "#menu", "menu", "C", "A hash symbol selects by id and a dot selects by class."),
            new QuizItem("Which unit is relative to the root element's font size?", "cm", "px", "pt", "rem", "D", "rem scales with the font size of the html element, which helps accessible, flexible layouts."),
            new QuizItem("What does position: sticky do?", "Keeps an element in view at a set offset while scrolling inside its container", "Always fixes it to the screen corner", "Floats it to the left", "Removes the element from the page", "A", "A sticky element behaves like relative until a scroll threshold is reached, then sticks."),
            new QuizItem("Which property controls the stacking order of overlapping positioned elements?", "layer", "z-index", "stack", "order", "B", "Higher z-index values are painted above lower ones for positioned elements."),
            new QuizItem("What does box-sizing: border-box change?", "It makes the element inline", "It removes all margins", "Width and height include padding and border", "It adds a visible border", "C", "With border-box, the declared width is the final visible width, which makes sizing predictable."),
            new QuizItem("Which approach designs for small screens first and then enhances for larger ones?", "Server-first", "Desktop-first", "Print-first", "Mobile-first", "D", "Mobile-first CSS starts with base styles and adds min-width media queries for larger screens."),
        },
        ["javascript"] = new[]
        {
            new QuizItem("Which keyword declares a block-scoped variable that can be reassigned?", "define", "let", "static", "const", "B", "let declares a block-scoped variable that can be reassigned."),
            new QuizItem("Which API is commonly used to find an element by its id?", "window.findId()", "html.get()", "document.getElementById()", "page.selectId()", "C", "document.getElementById selects an element using its id."),
            new QuizItem("What does the === operator check?", "Greater than or equal", "Equal value only", "Whether a value is assigned", "Equal value and equal type", "D", "Strict equality does not convert types, so 5 === \"5\" is false."),
            new QuizItem("Which array method adds an item to the end of an array?", "push()", "unshift()", "shift()", "pop()", "A", "push appends to the end; pop removes from the end; unshift adds to the start."),
            new QuizItem("What does typeof \"hello\" return?", "word", "string", "text", "char", "B", "The typeof operator returns the string \"string\" for text values."),
            new QuizItem("Which method runs a function when an event such as a click happens?", "attachFunction()", "onEvent()", "addEventListener()", "runOnEvent()", "C", "addEventListener registers a handler for the chosen event on an element."),
            new QuizItem("What does JSON.parse() do?", "Sends JSON to a server", "Converts an object into a JSON string", "Validates an HTML form", "Converts a JSON string into a JavaScript value", "D", "JSON.parse reads JSON text; JSON.stringify does the opposite."),
            new QuizItem("Which array method creates a new array by transforming every element?", "map()", "reduce()", "filter()", "forEach()", "A", "map returns a new array with the result of calling a function on each element."),
            new QuizItem("What does f(2, 3) return for const f = (a, b) => a + b;?", "undefined", "5", "23", "NaN", "B", "Both arguments are numbers, so + adds them."),
            new QuizItem("Which statement about const is correct?", "It makes object properties immutable", "It is function-scoped only", "The variable cannot be reassigned", "It can be redeclared in the same scope", "C", "const prevents reassignment of the variable, but an object it points to can still be changed."),
        },
        ["python"] = new[]
        {
            new QuizItem("Which function displays text on the screen in Python?", "echo()", "print()", "console.log()", "display()", "B", "print() writes values to standard output."),
            new QuizItem("What is the result of 7 // 2 in Python?", "1", "4", "3", "3.5", "C", "The // operator performs floor division and returns the whole-number part."),
            new QuizItem("Which keyword defines a function?", "function", "fun", "define", "def", "D", "Functions in Python start with the def keyword."),
            new QuizItem("Which line loops over the numbers 0 to 4?", "for i in range(5):", "loop i from 0 to 4", "for i in 0..4:", "for (i = 0; i < 5; i++)", "A", "range(5) produces 0, 1, 2, 3 and 4."),
            new QuizItem("What does len([10, 20, 30]) return?", "60", "3", "30", "2", "B", "len returns the number of items in the list."),
            new QuizItem("Which data type is written with square brackets, like [1, 2, 3]?", "tuple", "dictionary", "list", "set", "C", "Square brackets create a list; round brackets a tuple; curly braces a dictionary or set."),
            new QuizItem("What does print('Hi' + ' ' + 'there') display?", "Hithere", "Error", "Hi + there", "Hi there", "D", "The + operator joins strings together, including the space in the middle."),
            new QuizItem("Which keyword adds an extra condition after an if?", "elif", "elseif", "otherwise", "else if", "A", "Python uses elif as a short form of else if."),
            new QuizItem("How do you read text typed by the user in Python 3?", "scanf()", "input()", "get()", "read()", "B", "input() pauses the program and returns what the user typed as a string."),
            new QuizItem("What is the value of bool(0)?", "None", "Error", "False", "True", "C", "Zero, empty strings and empty collections are treated as False."),
        },
        ["pythondata"] = new[]
        {
            new QuizItem("Which Python structure stores key and value pairs?", "range", "tuple", "dictionary", "list", "C", "A dictionary maps keys to values, for example {\"name\": \"Asha\"}."),
            new QuizItem("What does sum([2, 4, 6]) / len([2, 4, 6]) calculate?", "The maximum", "The median", "The range", "The mean (average)", "D", "The total divided by the number of values is the arithmetic mean."),
            new QuizItem("In pandas, what is a DataFrame?", "A two-dimensional table of labelled rows and columns", "A plotting window", "A file format", "A single list of numbers", "A", "A DataFrame is the main pandas table structure, similar to a spreadsheet."),
            new QuizItem("Which pandas function reads a CSV file?", "load_table()", "read_csv()", "import_csv()", "open_csv()", "B", "pandas.read_csv loads comma-separated data into a DataFrame."),
            new QuizItem("What does df.head() show by default?", "Only the column names", "A summary of missing values", "The first five rows", "The last five rows", "C", "head() previews the top rows; tail() shows the last rows."),
            new QuizItem("Which method gives quick summary statistics such as count, mean, min and max?", "summary()", "inspect()", "stats()", "describe()", "D", "DataFrame.describe returns summary statistics for numeric columns."),
            new QuizItem("Why should data be cleaned before analysis?", "Missing or inconsistent values can lead to wrong conclusions", "It is only needed for charts", "Python refuses to read untidy data", "It makes the file smaller on disk", "A", "Analysis is only as reliable as the data it uses."),
            new QuizItem("What kind of value is {'name': 'Asha', 'score': 91}?", "list", "dictionary", "string", "tuple", "B", "Curly braces with key: value pairs create a dictionary."),
            new QuizItem("Which pandas method removes rows that contain missing values?", "remove()", "fillna()", "dropna()", "clean()", "C", "dropna drops rows or columns with missing data; fillna replaces them."),
            new QuizItem("What does [x * 2 for x in [1, 2, 3]] produce?", "[1, 2, 3, 1, 2, 3]", "[3, 6, 9]", "[1, 4, 9]", "[2, 4, 6]", "D", "The list comprehension doubles every item in the original list."),
        },
        ["cyber"] = new[]
        {
            new QuizItem("What is phishing?", "A firewall setting", "A fake message that tricks you into giving away information or clicking a harmful link", "A method for encrypting files", "A program that speeds up your computer", "B", "Phishing relies on deception, usually through email, text messages or fake websites."),
            new QuizItem("Which choice makes the strongest password?", "password123", "One strong password reused on every site", "A long, unique passphrase with a mix of characters", "Your name plus your birth year", "C", "Length and uniqueness matter most; reusing a password lets one breach expose many accounts."),
            new QuizItem("What does two-factor authentication (2FA) add?", "Faster logins", "Automatic virus removal", "A second copy of your password", "A second proof of identity beyond your password", "D", "2FA requires something extra, such as a code from an app, so a stolen password alone is not enough."),
            new QuizItem("What does HTTPS provide compared with HTTP?", "Encrypted communication between the browser and the site", "Free antivirus", "Protection from all malware", "Faster downloads in every case", "A", "HTTPS encrypts traffic in transit, but it does not prove that a site itself is trustworthy."),
            new QuizItem("What is the safest way to handle an unexpected attachment from an unknown sender?", "Open it to see if it is safe", "Do not open it; delete or report it", "Forward it to friends", "Switch off your antivirus first", "B", "Unexpected attachments are a common way to deliver malware."),
            new QuizItem("Why should software and devices be kept updated?", "Updates remove all passwords", "Updates are only for new emoji", "Updates fix known security vulnerabilities", "Updates slow devices down on purpose", "C", "Attackers target known flaws, and updates patch them."),
            new QuizItem("What is malware?", "A hardware component", "A kind of search engine", "A secure backup tool", "Software designed to harm or exploit a device or its data", "D", "Viruses, ransomware and spyware are all types of malware."),
            new QuizItem("What is the main purpose of a firewall?", "To filter network traffic according to security rules", "To compress files", "To store passwords", "To speed up Wi-Fi", "A", "A firewall allows or blocks connections based on rules."),
            new QuizItem("What does the principle of least privilege mean?", "Everyone receives administrator access", "Users get only the access they need to do their work", "Passwords must be short", "Only managers may use computers", "B", "Limiting access reduces the damage if an account is compromised."),
            new QuizItem("Which is a warning sign that a login page may be fake?", "The page loads quickly", "The page uses your language", "The web address is slightly misspelled or unfamiliar", "The page asks for a username", "C", "Check the full address carefully; fake sites often imitate real names with small changes."),
        },
        ["ds"] = new[]
        {
            new QuizItem("Which data structure follows last-in, first-out (LIFO)?", "Stack", "Queue", "Linked list", "Hash table", "A", "In a stack the most recently added item is removed first."),
            new QuizItem("Which data structure follows first-in, first-out (FIFO)?", "Hash table", "Queue", "Stack", "Binary tree", "B", "A queue serves items in the order they arrived."),
            new QuizItem("What is the time complexity of reading an array element by its index?", "O(n squared)", "O(n)", "O(1)", "O(log n)", "C", "Arrays store items contiguously, so any index can be reached directly in constant time."),
            new QuizItem("What is a key advantage of a linked list over an array?", "Instant access to any element by index", "It is always sorted", "It always uses less memory", "Inserting or removing nodes does not require shifting other elements", "D", "Linked list nodes can be re-linked without moving the rest of the data."),
            new QuizItem("What does binary search require?", "A sorted collection", "A hash table", "A linked list", "Only unique values", "A", "Binary search repeatedly halves a sorted range, so the data must already be in order."),
            new QuizItem("What is the worst-case time complexity of linear search?", "O(1)", "O(n)", "O(log n)", "O(n log n)", "B", "In the worst case every item must be checked."),
            new QuizItem("Which operation adds an item to a stack?", "pop", "enqueue", "push", "peek", "C", "push adds to the top of a stack; pop removes the top item."),
            new QuizItem("What does a hash table use to decide where to store a key?", "Alphabetical order", "A random choice every time", "A sorted array", "A hash function", "D", "The hash function turns a key into an index so it can be found quickly."),
            new QuizItem("Which sorting algorithm repeatedly swaps adjacent items that are out of order?", "Bubble sort", "Binary search", "Depth-first search", "Merge sort", "A", "Bubble sort compares neighbouring items and swaps them until the list is sorted."),
            new QuizItem("How many children can a node in a binary tree have at most?", "Unlimited", "Two", "One", "Three", "B", "Binary means each node has up to a left and a right child."),
        },
        ["sql"] = new[]
        {
            new QuizItem("Which SQL statement retrieves data from a table?", "UPDATE", "CREATE", "SELECT", "INSERT", "C", "SELECT reads rows and columns from one or more tables."),
            new QuizItem("Which clause filters individual rows before they are grouped?", "HAVING", "ORDER BY", "GROUP BY", "WHERE", "D", "WHERE filters rows; HAVING filters groups after aggregation."),
            new QuizItem("What does a PRIMARY KEY do?", "Uniquely identifies each row in a table", "Links to another database", "Encrypts the table", "Sorts the rows alphabetically", "A", "A primary key value must be unique and not null for every row."),
            new QuizItem("Which join returns only the rows that match in both tables?", "FULL OUTER JOIN", "INNER JOIN", "LEFT JOIN", "CROSS JOIN", "B", "INNER JOIN keeps only matching rows; outer joins also keep unmatched rows."),
            new QuizItem("Which clause sorts the results of a query?", "GROUP BY", "HAVING", "ORDER BY", "WHERE", "C", "ORDER BY sorts ascending by default, or descending with DESC."),
            new QuizItem("What does COUNT(*) return?", "The sum of all values", "The largest value", "The number of columns", "The number of rows", "D", "COUNT(*) counts rows in the result or group."),
            new QuizItem("What is a foreign key?", "A column that references the primary key of another table", "A password for the database", "A second primary key in the same table", "An index on every column", "A", "Foreign keys create relationships between tables and protect referential integrity."),
            new QuizItem("Which statement changes values in existing rows?", "SELECT", "UPDATE", "CREATE", "INSERT", "B", "UPDATE modifies existing rows, usually together with a WHERE clause."),
            new QuizItem("What does GROUP BY do?", "Permanently deletes duplicates", "Sorts the rows", "Combines rows with the same values so aggregates can be calculated for each group", "Creates a new table", "C", "GROUP BY is typically used with COUNT, SUM, AVG, MIN and MAX."),
            new QuizItem("Why is a database normalised?", "To avoid using keys", "To make every table as wide as possible", "To speed up typing", "To reduce duplicated data and keep it consistent", "D", "Normalisation splits data into related tables so each fact is stored once."),
        },
        ["git"] = new[]
        {
            new QuizItem("Which command shows changed and staged files?", "git log", "git status", "git push", "git clone", "B", "git status summarises the state of your working folder and staging area."),
            new QuizItem("What does git commit do?", "Deletes the repository", "Uploads the project to GitHub", "Records a snapshot of the staged changes in the project history", "Downloads changes from GitHub", "C", "A commit saves staged changes locally with a message."),
            new QuizItem("Which command copies a remote repository to your computer?", "git fork", "git copy", "git pull", "git clone", "D", "git clone downloads the repository with its full history."),
            new QuizItem("What is a branch used for?", "Working on a feature or fix separately from the main line of work", "Storing passwords", "Compressing files", "Backing up the operating system", "A", "Branches let you experiment safely and merge when the work is ready."),
            new QuizItem("Which command stages a file for the next commit?", "git init", "git add", "git push", "git commit", "B", "git add places changes in the staging area."),
            new QuizItem("What does git push do?", "Shows the history", "Creates a new branch", "Sends your local commits to a remote repository", "Downloads remote changes", "C", "Pushing publishes commits so others can see them."),
            new QuizItem("What does git pull do?", "Stages every file", "Creates a repository", "Deletes the last commit", "Fetches changes from the remote and merges them into your branch", "D", "git pull is a fetch followed by a merge."),
            new QuizItem("What is a pull request on GitHub?", "A proposal to merge changes from one branch into another, open for review", "A paid feature", "A private message to an owner", "A request to download a repository", "A", "Pull requests let teammates review and discuss changes before they are merged."),
            new QuizItem("Which file lists patterns of files that Git should not track?", ".gitkeep", ".gitignore", "README.md", ".gitconfig", "B", "Patterns in .gitignore keep build output and secrets out of the repository."),
            new QuizItem("Which command creates a new empty Git repository in the current folder?", "git create", "git start", "git init", "git new", "C", "git init sets up the hidden .git folder that stores the history."),
        },
        ["csharp"] = new[]
        {
            new QuizItem("Which keyword declares a method that returns no value?", "void", "none", "empty", "null", "A", "A void method performs work but does not return a result."),
            new QuizItem("Which type stores whole numbers in C#?", "string", "int", "double", "bool", "B", "int holds whole numbers; double holds decimal values."),
            new QuizItem("What does the string type represent in C#?", "True or false", "A single decimal digit", "Text", "A whole number", "C", "A string is a sequence of characters."),
            new QuizItem("Which loop always runs its body at least once?", "for", "while", "foreach", "do-while", "D", "do-while checks its condition after running the body."),
            new QuizItem("What is a class in C#?", "A blueprint that defines data and behaviour for objects", "A database table", "A file extension", "A single variable", "A", "Objects are created from classes."),
            new QuizItem("Which access modifier limits a member to its own class?", "public", "private", "protected", "internal", "B", "private members cannot be used outside the class that declares them."),
            new QuizItem("What does var x = 5; do?", "Is invalid in C#", "Creates a constant", "Lets the compiler infer the type, here int", "Creates an untyped dynamic variable", "C", "var is implicitly typed: the type is fixed at compile time from the value."),
            new QuizItem("Which collection holds an ordered, resizable list of items?", "Math", "Console", "string", "List<T>", "D", "List<T> grows as items are added."),
            new QuizItem("What is the purpose of try and catch?", "To handle exceptions without crashing the program", "To import namespaces", "To repeat code", "To declare variables", "A", "Code that may fail goes in try; the catch block responds to the error."),
            new QuizItem("Which operator checks whether two values are equal?", "=", "==", "&&", "=>", "B", "= assigns a value, while == compares two values."),
        },
        ["aspnet"] = new[]
        {
            new QuizItem("In MVC, which part receives a request and decides what response to return?", "Model", "Controller", "Layout", "View", "B", "Controllers handle requests, work with models and choose a view or result."),
            new QuizItem("Which part of MVC produces the HTML the user sees?", "Model", "Route", "View", "Controller", "C", "Views use Razor to turn data into HTML."),
            new QuizItem("What does Razor let you do in a .cshtml file?", "Compile CSS", "Write SQL queries", "Create images", "Mix C# code with HTML to generate pages", "D", "Razor expressions start with the @ symbol."),
            new QuizItem("Which attribute protects a POST action against cross-site request forgery?", "[ValidateAntiForgeryToken]", "[AllowAnonymous]", "[HttpGet]", "[Authorize]", "A", "The anti-forgery token proves the form was rendered by your own site."),
            new QuizItem("What is routing?", "Storing sessions", "Mapping a URL to a controller action", "Compressing responses", "Encrypting URLs", "B", "Routing decides which action handles each request."),
            new QuizItem("What does [Authorize] do?", "Hashes passwords", "Caches the page", "Requires the user to be signed in, optionally in a given role", "Redirects to HTTPS", "C", "Unauthenticated users are redirected to the login page."),
            new QuizItem("Which Entity Framework Core class represents a session with the database?", "ViewBag", "Program", "ModelState", "DbContext", "D", "A DbContext exposes DbSet properties and tracks changes until SaveChanges is called."),
            new QuizItem("What is the role of the model in MVC?", "Represents data and business rules", "Renders HTML", "Sends emails", "Handles URL routing", "A", "Models describe the data the application works with."),
            new QuizItem("Which feature passes small amounts of data from a controller to a view without a strongly typed model?", "web.config", "ViewBag", "appsettings.json", "Program.cs", "B", "ViewBag and ViewData carry extra values to the view."),
            new QuizItem("What does ModelState.IsValid tell you?", "Whether the database is online", "Whether the page is cached", "Whether model binding and validation succeeded", "Whether the user is signed in", "C", "IsValid is false when validation attributes or binding report errors."),
        },
        ["linux"] = new[]
        {
            new QuizItem("Which command lists the files in a directory?", "cd", "cat", "ls", "pwd", "C", "ls lists directory contents."),
            new QuizItem("Which command shows the current working directory?", "cd", "echo", "ls", "pwd", "D", "pwd stands for print working directory."),
            new QuizItem("Which command changes directory?", "cd", "mkdir", "ls", "cat", "A", "cd followed by a path moves you to that folder."),
            new QuizItem("Which command creates a new directory?", "cd", "mkdir", "rmdir", "touch", "B", "mkdir makes a directory; touch creates an empty file."),
            new QuizItem("What does chmod +x script.sh do?", "Deletes the file", "Changes its owner", "Makes the file executable", "Shows its contents", "C", "chmod changes permissions; +x adds execute permission."),
            new QuizItem("Which command displays the contents of a file?", "ls", "cd", "mkdir", "cat", "D", "cat prints a file to the terminal."),
            new QuizItem("What does the pipe symbol | do on the command line?", "Sends the output of one command into another", "Comments out code", "Deletes the output", "Runs commands on different computers", "A", "Pipes let you combine small commands, for example ls | grep txt."),
            new QuizItem("Which command removes a file?", "touch", "rm", "mv", "cp", "B", "rm deletes files, so use it carefully."),
            new QuizItem("What does sudo do?", "Updates all packages automatically", "Shows disk usage", "Runs a command with administrator privileges", "Shuts down the computer", "C", "sudo temporarily elevates privileges for one command."),
            new QuizItem("Which command searches text for a pattern?", "tar", "chmod", "ping", "grep", "D", "grep prints the lines that match a pattern."),
        },
        ["networking"] = new[]
        {
            new QuizItem("What does an IP address identify?", "A website's colour scheme", "A file's size", "A user's password", "A device's address on a network", "D", "IP addresses let devices find each other on a network."),
            new QuizItem("What does DNS do?", "Translates domain names into IP addresses", "Stores web pages", "Assigns Wi-Fi passwords", "Encrypts web traffic", "A", "DNS is like a phone book for the internet."),
            new QuizItem("Which protocol is used to load ordinary (unencrypted) web pages?", "SMTP", "HTTP", "SSH", "FTP", "B", "HTTP is the protocol of the web; HTTPS is its encrypted version."),
            new QuizItem("Which port does HTTPS use by default?", "21", "80", "443", "25", "C", "HTTP uses 80, HTTPS uses 443, FTP uses 21 and SMTP uses 25."),
            new QuizItem("What is a router's main job?", "Cooling servers", "Storing files", "Displaying web pages", "Forwarding data between networks", "D", "Routers decide where to send packets next."),
            new QuizItem("What does LAN stand for?", "Local Area Network", "Linked Application Network", "Local Access Number", "Long Access Node", "A", "A LAN connects devices in a small area such as a home or office."),
            new QuizItem("Which protocol is commonly used to send email between servers?", "HTTP", "SMTP", "DNS", "DHCP", "B", "SMTP is the Simple Mail Transfer Protocol."),
            new QuizItem("What does DHCP do?", "Translates domain names", "Blocks viruses", "Automatically assigns IP addresses to devices", "Encrypts Wi-Fi", "C", "DHCP saves you from configuring addresses by hand."),
            new QuizItem("What does the ping command test?", "CPU temperature", "Password strength", "Disk speed", "Whether a host is reachable and how long replies take", "D", "ping sends small test packets and measures the response."),
            new QuizItem("Which range is a private IPv4 address range?", "192.168.0.0 to 192.168.255.255", "142.250.0.0 to 142.250.255.255", "1.1.1.0 to 1.1.1.255", "8.8.8.0 to 8.8.8.255", "A", "Private ranges such as 192.168.x.x are used inside local networks and are not routed on the public internet."),
        },
        ["cloud"] = new[]
        {
            new QuizItem("What does IaaS stand for?", "Information and Analytics Software", "Internet as a Service", "Infrastructure as a Service", "Integrated Apps as a Service", "C", "IaaS provides virtual machines, storage and networking on demand."),
            new QuizItem("Which service model delivers ready-to-use software over the internet, such as web email?", "On-premises", "PaaS", "IaaS", "SaaS", "D", "With SaaS the provider runs everything and you just use the application."),
            new QuizItem("What is a key benefit of cloud computing?", "Paying for and scaling resources as needed", "Unlimited free storage", "No internet connection is required", "Fixed hardware costs", "A", "Cloud resources can be added or removed to match demand."),
            new QuizItem("What is a region in cloud computing?", "A programming language", "A geographic area that contains cloud data centres", "A type of user account", "A billing invoice", "B", "Choosing a nearby region can reduce latency and help meet data rules."),
            new QuizItem("What does shared responsibility mean?", "Nobody is responsible", "The provider secures everything", "The provider secures the cloud infrastructure and the customer secures their own data and access", "Customers secure the buildings", "C", "Security duties are divided between provider and customer."),
            new QuizItem("Which task suits object storage?", "Rendering an HTML page", "Calculating an invoice", "Running a relational database engine", "Storing images and backups as objects in a bucket", "D", "Object storage is designed for large amounts of unstructured files."),
            new QuizItem("What is elasticity?", "Automatically scaling resources up or down with demand", "Copying data weekly", "Buying permanent hardware", "Encrypting data", "A", "Elastic systems grow during busy periods and shrink when demand drops."),
            new QuizItem("What does PaaS provide?", "Only raw hardware", "A platform to build and deploy apps without managing servers", "Only domain names", "Only email", "B", "PaaS handles the operating system and runtime so developers focus on code."),
            new QuizItem("Why use more than one availability zone?", "To remove the need for backups", "To make storage free", "To keep an application running if one data centre fails", "To hide your IP address", "C", "Spreading across zones improves resilience."),
            new QuizItem("What is a common way to control cloud costs?", "Leave all resources running", "Ignore budgets", "Disable billing alerts", "Monitor usage and shut down unused resources", "D", "Idle resources still cost money, so review them regularly."),
        },
        ["uiux"] = new[]
        {
            new QuizItem("What is a wireframe?", "A low-fidelity layout sketch of a screen", "A colour palette", "Final production code", "A user survey", "A", "Wireframes show structure and content placement before visual design."),
            new QuizItem("What does UX stand for?", "User Extension", "User Experience", "Unified Execution", "Universal Exchange", "B", "UX is about how a person feels and succeeds when using a product."),
            new QuizItem("What is visual hierarchy?", "Using as many colours as possible", "Ordering items alphabetically", "Arranging elements so the most important ones are noticed first", "Hiding the navigation", "C", "Size, colour, contrast and spacing guide the eye."),
            new QuizItem("Which text choice is easiest to read?", "Red text on dark blue", "Yellow text on white", "Light grey text on white", "Dark text on a light background with strong contrast", "D", "Sufficient contrast is essential for readability and accessibility."),
            new QuizItem("Why test a design with real users?", "To discover usability problems early", "To avoid accessibility work", "To skip wireframes", "To make the design more colourful", "A", "Watching real people reveals problems the designer cannot see."),
            new QuizItem("What does accessibility aim to achieve?", "More advertising", "Products that people with a wide range of abilities can use", "Faster loading only", "Fewer pages", "B", "Accessible design helps everyone, including people using assistive technology."),
            new QuizItem("What is a user flow?", "A server log", "A colour scheme", "The path a user takes to complete a task", "A CSS animation", "C", "User flows map the steps from a starting point to a goal."),
            new QuizItem("Which principle says buttons and links should look clickable?", "Normalisation", "Encapsulation", "Latency", "Affordance", "D", "Affordance is the visual hint about how something can be used."),
            new QuizItem("What is the purpose of white space?", "To improve clarity and focus by giving elements room", "To hide errors", "To speed up loading", "To waste screen space", "A", "Generous spacing makes content easier to scan."),
            new QuizItem("What is a persona?", "A font family", "A fictional but research-based description of a typical user", "A real customer's password", "A login page", "B", "Personas keep design decisions focused on real user needs."),
        },
        ["spreadsheets"] = new[]
        {
            new QuizItem("Which formula adds the values in cells A1 to A5?", "=ADD(A1,A5)", "=COUNT(A1:A5)", "=SUM(A1:A5)", "=A1&A5", "C", "SUM adds every number in the range."),
            new QuizItem("Which function calculates the arithmetic mean?", "COUNT", "MAX", "ROUND", "AVERAGE", "D", "AVERAGE adds the numbers and divides by how many there are."),
            new QuizItem("What does an absolute reference such as $A$1 do?", "Keeps the reference fixed when the formula is copied", "Hides the cell", "Converts the cell to text", "Makes the reference change when copied", "A", "The dollar signs lock the column and the row."),
            new QuizItem("Which function counts how many cells contain numbers?", "IF", "COUNT", "LEN", "SUM", "B", "COUNT counts numeric cells; COUNTA counts non-empty cells."),
            new QuizItem("What does VLOOKUP do?", "Sorts the data", "Draws a chart", "Finds a value in the first column of a table and returns a value from another column", "Protects the sheet", "C", "VLOOKUP is a classic way to look up related information."),
            new QuizItem("What is a pivot table used for?", "Editing photos", "Sending email", "Creating slideshows", "Summarising and analysing large sets of data", "D", "Pivot tables regroup data so you can see totals and patterns quickly."),
            new QuizItem("Which function returns different results depending on a condition?", "IF", "TODAY", "SUM", "ROUND", "A", "IF tests a condition and returns one value when true and another when false."),
            new QuizItem("Which chart is best for showing parts of a whole?", "Radar chart", "Pie chart", "Line chart", "Scatter plot", "B", "A pie chart shows how a total is divided into shares."),
            new QuizItem("What is the purpose of data validation?", "To colour cells", "To print sheets", "To restrict what can be entered in a cell", "To merge cells", "C", "Validation rules reduce typing mistakes, for example by offering a drop-down list."),
            new QuizItem("What does freezing panes do?", "Deletes rows", "Locks the file with a password", "Prints in colour", "Keeps header rows or columns visible while you scroll", "D", "Frozen headers help you read long tables."),
        },
    };

    /// <summary>Which question topics apply to a course, decided from its title.</summary>
    public static List<string> TopicsFor(string? title)
    {
        var t = (title ?? string.Empty).ToLowerInvariant();
        var topics = new List<string>();
        if (t.Contains("asp.net")) topics.Add("aspnet");
        if (t.Contains("c#")) topics.Add("csharp");
        if (t.Contains("html")) topics.Add("html");
        if (t.Contains("css") || t.Contains("responsive")) topics.Add("css");
        if (t.Contains("javascript")) topics.Add("javascript");
        if (t.Contains("python data") || t.Contains("data analysis")) topics.Add("pythondata");
        else if (t.Contains("python")) topics.Add("python");
        if (t.Contains("cybersecurity")) topics.Add("cyber");
        if (t.Contains("data structures")) topics.Add("ds");
        if (t.Contains("sql")) topics.Add("sql");
        if (t.Contains("github")) topics.Add("git");
        if (t.Contains("linux")) topics.Add("linux");
        if (t.Contains("network")) topics.Add("networking");
        if (t.Contains("cloud")) topics.Add("cloud");
        if (t.Contains("ui/ux") || t.Contains("ux design")) topics.Add("uiux");
        if (t.Contains("spreadsheet")) topics.Add("spreadsheets");
        return topics;
    }
}
