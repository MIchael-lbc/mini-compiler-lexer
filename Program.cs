using System;
using System.ComponentModel;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using static System.Net.Mime.MediaTypeNames;

/*
 * Pre-Notes : 
 * S is start-symbol / statement
 * C is condition
 * U is update
 * I is initialization
 * A is assignment / Body
 * 
 * 
 * 
 * This code will never be completed successfully as it will alaways encounter a semantic error 
 * due to "sum" being used without declaration 
 * 
 * we have three fixes for this issue :
 * 
 *  One :
 *  Allow "sum" to be treated as an external/global variable  
 *  In that case, remove line  the T.use(_ast.A.L) check
 * 
 *  Two : 
 *  Add a declaration inside the loop :
 *  int sum = 0;
 *  sum += X;
 *  which is an illogical solution because value of some is lost but is a correct semanticlu
 *  
 *  Three : 
 *  adjust grammer and declare sum before loop by doing the following 
 *  
 *  Adjusted CFG :
 *  New_start -> D S
 *  D-> int ID Eq Num Semi
 *  contiue normally with S as before 
 *  
 *  adjust the code accordingly to parse D before S and add sum to symbol table and now in main 
 *  call parse New_start instead of parse S where New parses D then S then continues noramllu
 * 
 * these were all the solution that we came up with we implemnted one for simplicty 
 * all screenshots were taken with that imlemntation an the original implementation is commented 
 */



//defines all possible token types.
enum Tokens // This defines a list of constant names that represent all possible token types the lexer can generate. 
{
    For, Int,                  //reserved words
    Eq, LEq, Inc, PEq, Plus, Semi, //Special symbols
    ID,                       //identifier 
    Num,                      //Numbers
    Lp, Rp, Lb, Rb,              //bracket
    non,
    End
}
//Holds or store a single token and print the type with token if the user wrote the word if not they print the type only
class Token //It stores one piece of the code (type + text) 
{
    //Type is the token type from the enum
    public Tokens Type { get; set; } //classfication
    //Word is the text that was scanned.
    public string Word { get; set; } //actual string value

    public Token(Tokens type, string word = "") //It defines a constructor with two parameters: 
    {
        //1)type==>This holds the enum value:Tokens.For
        //2)word==>This holds the actual string value:"for"

        //we store both for  comparsion used in parsing and for printing
        //if (token.Type == Tokens.For) ==>Does this token belong to category FOR?
        //Console.WriteLine(token.Word); // "for"  -==>What exact word did I read?

        Type = type; //category
        Word = word; //// actual characters
    }

    public void PrintToken()
    {
        if (Word != "") //only print word if it exists
        {

            Console.WriteLine($"Type : {Type} \n CharValue : {Word}");
            //{Type} ==>it likes a catogery
        }
        else
        {
           // If not, print only the type.
            Console.WriteLine($"Type : {Type}");
        }
    }

}
//Converts the source code string into tokens and also it checks for  multi character tokens like <= , ++ , +=
class LexerAnalysis  //This class contains the actual scanner logic
{
    //If removed
    //Tokenizer cannot track input or output anything.
    public string statment; //This holds the input code that the lexer will scan.
    public int current; // current to track current char =]>current = 5 (reading '+')
    public List<Token> tokens { get; set; } // list toi save tokens 
    //This is the output list that stores all detected tokens.
    //output list of recognized tokens	{ ID("sum"), PEq("+="), ID("X") }
    public LexerAnalysis(string statment) //constructor 
    {
        this.statment = statment;
      current = 0; //initialize it to zero to start at beginning,// index inside the string
        tokens = new List<Token>(); //tokens	output list of recognized tokens	{ ID("sum"), PEq("+="), ID("X") }
    }

    //It does NOT change current
    //we used it for multi character tokens like <= , ++ , +=
    //without it you cannot detect ++,you cannot detect +=,you cannot detect <=
    public char LookAhead()    //It looks at the next character without moving forward
    {
        //LookAhead is required by LL parsers
        //LL parsing depends on predicting what token comes next.
        if (current >= statment.Length)
        {
            //null terminator:If the pointer is outside the string, return a special symbol that tells the lexer the input is finished.”
            return '\0'; //The lexer loop uses it to know when to stop.
        }
        else
        {
            return statment[current];
        }
    }
    //current increases every time the lexer consumes a character, because NextChar() increments it. and then move forwared
    public char NextChar() //move current
    {
        if (current >= statment.Length)
        {
            return '\0';
        }
        else
        {
            return statment[current++];
        }
    }
    //this method increments current indirectly
//Because SkipSpace calls NextChar() inside a loop:
    public void SkipSpace()
    {
        //the loop addition was an AI suggestion in case of multiple spaces
        while (char.IsWhiteSpace(LookAhead()))
        {
            NextChar();//increments current
        }
    }

    //the underscore in each method below was an AI suggetsion because ids can start with _
    private bool WordStart(char current)
    {
        return char.IsLetter(current) || current == '_';
    }

    private bool WordPart(char current)
    {
        return char.IsLetterOrDigit(current) || current == '_';
    }

    private bool IsDigit(char current)
    {
        return current >= '0' && current <= '9';
    }


    public List<Token> Tokenize()
    {
        tokens.Clear();
        SkipSpace();
        char ch = LookAhead();
        while (true)
        {
            SkipSpace();
            ch = LookAhead();
            if (ch == '\0')
            {
                break;
            }
            //check character by character while looking ahead to find t out what toekn it is 
            if (ch == '<')
            {
                NextChar();
                if (LookAhead() == '=')
                {
                    NextChar();
                    tokens.Add(new Token(Tokens.LEq));
                    continue;
                }
                else
                {
                    tokens.Add(new Token(Tokens.non, "<"));
                    continue;
                }

            }

            if (ch == '+')
            {
                NextChar();
                if (LookAhead() == '+') //LookAhead() → checks the next char without moving current
                {
                    NextChar();// consume first '+'
                    tokens.Add(new Token(Tokens.Inc, "++"));
                    continue;
                }
                else if (LookAhead() == '=')
                {
                    NextChar();
                    tokens.Add(new Token(Tokens.PEq, "+="));
                    continue;
                }
                else
                {
                    tokens.Add(new Token(Tokens.Plus, "+"));
                    continue;
                }
            }
           // =========================================================================================
            if (ch == '(')
            {
                NextChar();
                tokens.Add(new Token(Tokens.Lp, "("));
                continue;
            }
            if (ch == ')')
            {
                NextChar();
                tokens.Add(new Token(Tokens.Rp, ")"));
                continue;
            }
            if (ch == '{')
            {
                NextChar();
                tokens.Add(new Token(Tokens.Lb, "{"));
                continue;
            }
            if (ch == '}')
            {
                NextChar();
                tokens.Add(new Token(Tokens.Rb, "}"));
                continue;
            }
            if (ch == ';')
            {
                NextChar();
                tokens.Add(new Token(Tokens.Semi, ";"));
                continue;
            }
            if (ch == '=')
            {
                NextChar();
                tokens.Add(new Token(Tokens.Eq, "="));
                continue;
            }

            //StringBuilder was a suggestion found online on netmatze 
            if (WordStart(ch))
            {
                StringBuilder s = new StringBuilder();
                s.Append(NextChar());

                while (WordPart(LookAhead()))
                {
                    s.Append(NextChar());
                }

                SkipSpace();
                string word = s.ToString();

                if (word == "for")
                {
                    tokens.Add(new Token(Tokens.For, "for"));
                    //Tokens.For ==>Represents what kind of token it is.
                    // This is the category or type.

                    //for==>This is the actual characters you read from the code.
                    //Represents the exact text from the input.
                }
                else if (word == "int")
                {
                    tokens.Add(new Token(Tokens.Int, "int"));
                }
                else
                {
                    tokens.Add(new Token(Tokens.ID, word));
                }
                continue;
            }
            if (IsDigit(ch))
            {
                StringBuilder s = new StringBuilder();
                s.Append(NextChar());

                while (IsDigit(LookAhead()))
                {
                    s.Append(NextChar());
                }
                SkipSpace();
                string num = s.ToString();

                tokens.Add(new Token(Tokens.Num, num));

                continue;
            }
            //if there is a comment at an end of line or end of statment skip
            if (ch == '/')
            {
                NextChar();
                if (LookAhead() == '/')
                {
                    while (ch != '\n' && ch != '\0')
                    {
                        ch = NextChar();
                    }
                }

                SkipSpace();
                continue;
            }



            //if the charcter is non existent add as non 
            tokens.Add(new Token(Tokens.non, NextChar().ToString()));

        }

        //end of token list 
        tokens.Add(new Token(Tokens.End, ""));

        return tokens;
    }

}
//It allows 
//• LookAhead for tokens 
//• NextToken to consume tokens
class TokenTracking //Lets the parser read tokens one by one
{
    public List<Token> LexTokens;
    public int current; //Tracks which token the parser is reading.
    public TokenTracking(List<Token> inTokens)
    {
        LexTokens = inTokens;
        current = 0;
    }
    public Token LookAhead() //See the next token without consuming it.
//Parser uses LookAhead to predict grammar rules.
    {
        if (current >= LexTokens.Count)
        {
            return new Token(Tokens.End, "");
        }
        else
        {
            return LexTokens[current];
        }
    }
    public Token NextToken()
        //Move to the next token.
//Parser uses this to match input sequentially.
    {
        if (current >= LexTokens.Count)
        {
            return new Token(Tokens.End, "");
        }
        else
        {
            return LexTokens[current++];
        }
    }
}

class SNode
{
    public INode I;
    public CNode C;
    public UNode U;
    public ANode A;

    //we originally wrote normally line by line but we asked google gemini how to format it as a tree 
    public void PrintAST()
    {
        Console.WriteLine("AST");

        Console.WriteLine("S");
        Console.WriteLine("├── I");
        Console.WriteLine($"│    ├── Name  : {I.Name}");
        Console.WriteLine($"│    └── Value : {I.Value}");

        Console.WriteLine("├── C");
        Console.WriteLine($"│    ├── Name  : {C.Name}");
        Console.WriteLine($"│    └── Limit : {C.Limit}");

        Console.WriteLine("├── U");
        Console.WriteLine($"│    └── Name  : {U.Name}");

        Console.WriteLine("└── A");
        Console.WriteLine($"     ├── L : {A.L}");
        Console.WriteLine($"     └── R : {A.R}");
    }

    public void PrintAnnotatedAST()
    {
        Console.WriteLine("\nAnnotated AST");

        Console.WriteLine("S");

        // I-node
        Console.WriteLine($"├── I (Type = {I.Type})");
        Console.WriteLine($"│    ├── Name  : {I.Name}");
        Console.WriteLine($"│    └── Value : {I.Value}");

        // C-node
        Console.WriteLine($"├── C (Type = {C.Type})");
        Console.WriteLine($"│    ├── Name  : {C.Name}");
        Console.WriteLine($"│    └── Limit : {C.Limit}");

        // U-node
        Console.WriteLine($"├── U (Type = {U.Type})");
        Console.WriteLine($"│    └── Name  : {U.Name}");

        // A-node
        Console.WriteLine($"└── A (Type = {A.Type})");
        Console.WriteLine($"     ├── L : {A.L}");
        Console.WriteLine($"     └── R : {A.R}");
    }

}

//Nodes to hel in formation fo AST
struct INode
{
    public string Name;
    public string Value;
    public string Type;

}

struct CNode
{
    public string Name;
    public string Limit;
    public string Type;
}

struct UNode
{
    public string Name;
    public string Type;
}

struct ANode
{
    public string L;
    public string R;
    public string Type;
}

class LLParser
{
    public TokenTracking T;

    public LLParser(TokenTracking t)
    {
        T = t;
    }

    public void Match(Tokens predicted)
    {
        Token next = T.LookAhead();
        if (next.Type == predicted)
        {
            Console.WriteLine($"Match : {predicted}");
            T.NextToken();
        }
        else
        {
            Console.WriteLine($"Syntax Error : predicted {predicted}, found {next.Type}");
            //best way to terminate program 
            Environment.Exit(1);
        }
    }

    //Non terminal parsimg functions 

    public SNode ParseS()
    {
        Console.WriteLine("S -> For Lp I Semi C Semi U Rp Lb A Rb");

        SNode S = new SNode();

        Match(Tokens.For);

        Match(Tokens.Lp);

        S.I = ParseI();

        Match(Tokens.Semi);

        S.C = ParseC();

        Match(Tokens.Semi);

        S.U = ParseU();

        Match(Tokens.Rp);

        Match(Tokens.Lb);

        S.A = ParseA();

        Match(Tokens.Rb);

        return S;
    }

    public INode ParseI()
    {
        Console.WriteLine("I -> Int ID Eq Num");

        INode tmp = new INode();

        Match(Tokens.Int);
        tmp.Name = T.LookAhead().Word;

        Match(Tokens.ID);

        Match(Tokens.Eq);

        tmp.Value = T.LookAhead().Word;
        Match(Tokens.Num);


        return tmp;

    }

    public CNode ParseC()
    {
        Console.WriteLine("C -> ID LEq Num");

        CNode tmp = new CNode();

        tmp.Name = T.LookAhead().Word;
        Match(Tokens.ID);

        Match(Tokens.LEq);

        tmp.Limit = T.LookAhead().Word;
        Match(Tokens.Num);

        return tmp;
    }

    public UNode ParseU()
    {
        Console.WriteLine("U -> ID Inc");

        UNode tmp = new UNode();

        tmp.Name = T.LookAhead().Word;
        Match(Tokens.ID);

        Match(Tokens.Inc);

        return tmp;
    }

    public ANode ParseA()
    {
        Console.WriteLine("A -> ID PEq ID Semi");

        ANode tmp = new ANode();

        tmp.L = T.LookAhead().Word;
        Match(Tokens.ID);

        Match(Tokens.PEq);

        tmp.R = T.LookAhead().Word;
        Match(Tokens.ID);

        Match(Tokens.Semi);

        return tmp;
    }

}

//Symbol table node to help with easier managment of data 
struct SymbolNode
{
    public string name;
    public string type;
}

class SymbolTable
{
    public List<SymbolNode> T = new List<SymbolNode>();


    public void add(string _name, string _type)
    {
        foreach (var n in T)//check for duplicate declaration 
        {
            if (n.name == _name)
            {
                Console.WriteLine($"Semantic Error : Variable {_name} already declared");
                Environment.Exit(1);
            }
        }

        SymbolNode _n = new SymbolNode();
        _n.name = _name;
        _n.type = _type;
        T.Add(_n);
    }

    public void use(string _name)
    {
        bool found = false;

        foreach (var n in T)
        {
            if (n.name == _name)
            {
                found = true;
                break;
            }
        }

        if (!found)
        {
            Console.WriteLine($"Semantic Error : Variable {_name} used before declaration");
            Environment.Exit(1);
        }
    }

    public void Print()
    {
        Console.WriteLine("\nSymbol Table :");
        foreach (var n in T)
        {
            Console.WriteLine($"  {n.name} : {n.type}");
        }
        Console.WriteLine();
    }



}

class SemanticAnalysis
{
    public SymbolTable T = new SymbolTable();

    public bool SolOne = false;

    public void Analysis(SNode _ast)
    {
        _ast.I.Type = "int";

        _ast.C.Type = "bool";

        _ast.U.Type = "int";

        _ast.A.Type = "int";

        T.add(_ast.I.Name, _ast.I.Type);

        T.use(_ast.C.Name);

        T.use(_ast.U.Name);

        if (!SolOne)
        {
            T.use(_ast.A.L);  // strict mode (Solution 1 disabled)
        }
        else
        {
            Console.WriteLine($"Information : {_ast.A.L} treated as external/global (Solution One enabled)");
        }

        T.use(_ast.A.R);

        if (_ast.I.Name != _ast.C.Name)
        {
            Console.WriteLine($"Warning : Condition uses {_ast.C.Name} but loop variable is {_ast.I.Name}");
        }

        if (_ast.I.Name != _ast.U.Name)
        {
            Console.WriteLine($"Warning : Update uses {_ast.U.Name} but loop variable is {_ast.I.Name}");
        }

        T.Print();

    }


    public SemanticTree BuildTree(SNode ast)
    {
        SemanticTree ST = new SemanticTree();

        ST.Lo = ast.I.Name;
        ST.I = ast.I.Value;
        ST.C = ast.C.Limit;
        ST.U = ast.U.Name + "++";
        ST.AL = ast.A.L;
        ST.AR = ast.A.R;

        return ST;
    }
}

class SemanticTree
{
    public string Lo;
    public string I;
    public string C;
    public string U;
    public string AL;
    public string AR;

    public void print()
    {
        Console.WriteLine("Semantic Tree : ");

        Console.WriteLine("ForLoop");
        Console.WriteLine($"├── LoopVariable     : {Lo}");
        Console.WriteLine($"├── InitValue        : {I}");
        Console.WriteLine($"├── ConditionLimit   : {C}");
        Console.WriteLine($"├── UpdateOperation  : {U}");
        Console.WriteLine("└── BodyOperation");
        Console.WriteLine($"     ├── LHS : {AL}");
        Console.WriteLine($"     └── RHS : {AR}");
    }

}


// class Program
//Purpose
//The entry point of the compiler project.
//Steps
//Input string
//Lexical analysis
//Syntax analysis
//Semantic analysis
//Print everything
//If removed
//Nothing runs.




class Program
{
    static void Main()
    {
        string statment = "for (int X = 0; X <= 100; X++) { sum += X; }";

        LexerAnalysis l = new LexerAnalysis(statment);
        List<Token> tokens = l.Tokenize();

        Console.WriteLine("Tokens :");

        foreach (var token in tokens)
        {
            token.PrintToken();
        }

        Console.WriteLine("\nCFG: \n"
            + "S -> for Lp I Semi C Semi U Rp Lb A Rb \n"
            + "I -> int ID = Num \n"
            + "C -> ID LEq Num \n"
            + "U -> ID Inc \n"
            + "A ->  ID PEq ID Semi \n");

        Console.WriteLine("Syntax Analysis : ");

        TokenTracking T = new TokenTracking(tokens);

        LLParser P = new LLParser(T);

        SNode AST = P.ParseS();

        AST.PrintAST();

        Console.WriteLine("Semantic Analysis : ");

        SemanticAnalysis S = new SemanticAnalysis();

        S.SolOne = true; // Enable Solution One to treat sum as external/global

        S.Analysis(AST);

        AST.PrintAnnotatedAST();

        SemanticTree ST = S.BuildTree(AST);

        ST.print();
    }



}


