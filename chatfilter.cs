//custom filter script based on the functionality of vFilter
//admins are able to edit the filter, listen to unfiltered messages, and list current filters
//admins may also add antifilter words. words that prevent filtering if they are included with whitespace 
//the filter should be able to ignore white space and special characters when filtering string
//if a replacement is supplied then the filter will replace the word with the replacement. otherwise block the message
    //when searching for a word whitespace and speical characters are removed
    //if the word is present check if a anti filter isn't included in its construction
    //if it passes this test continue with filtering
$DataInstance::chatFilter = 6;
ServerGroup.schedule(100,"DataInstance_ListLoad");

function ChatFilter_NoRepeatChars(%string)
{
    %count = strLen(%string);
    for(%i = 0; %i < %count; %i++)
    {
        %char = getSubStr(%string,%i,1);
        if(%char $= %prevChar)
        {
            continue;
        } 

        %s = %s @ %char;
        %prevChar = %char;
    }
    return %s;
}

function ChatFilter_FilterFeedback(%list,%index)
{
    %data = ServerGroup.DataInstance($DataInstance::chatFilter);
    if(%list $= "AntiFilter")
    {
        %name = "\c5!";
    }
    else
    {
        %name = "\c3";
        %replace = %data.filterReplace[%index];
    }

    %s = %name @ %index + 1 @"\c7|\c6"@ getField(IndexList_Get(%data,%list,%index),0);
    if(%data.filterReplace[%index] !$= "")
    {
        if(%replace $= "")
        {
            return %s;
        }

        return %s SPC "\c0->\c6" SPC %replace;
    }
    return ltrim(%s);
}

//filter functions
function serverCmdChatFilter(%client,%a,%b,%c,%d,%e,%f,%g,%h,%i,%j,%k,%l,%m,%n)
{
    if(!%client.isAdmin)
    {
        return;
    }

    %string = trim(%a SPC %b SPC %c SPC %d SPC %e SPC %f SPC %g SPC %h SPC %i SPC %j SPC %k SPC %l SPC %m SPC %n);
    if(strLen(%string) == 0)
    {
        %client.chatMessage("Command Help");
        return;
    }

    %data = ServerGroup.DataInstance($DataInstance::chatFilter);
    %command = firstWord(%string);
    %arguments = restWords(%string);
    switch$(%command)
    {
    case "Add":
        if(%arguments $= "")
        {
            %client.chatMessage("Add Help");
            return;
        }

        if(getSubStr(%arguments,0,1) $= "!")
        {
            %value = getSubStr(%arguments,1,999999);
            %list = "AntiFilter";
        }
        else
        {
            %value = %arguments;
            %list = "Filter";
        }

        %found = IndexList_Find(%data,%list,"%a $=" @ %value);
        if(%found >= 0)
        {
            %client.chatMessage("\c5Already exists "@ChatFilter_FilterFeedback(%list,%found));
            return;
        }

        IndexList_Insert(%data,%list,%value TAB ChatFilter_NoRepeatChars(%value));
        %client.chatMessage("\c3Added "@ChatFilter_FilterFeedback(%list,IndexList_Count(%data,%list) - 1));
        ServerGroup.DataInstance_ListSave();
    case "Replace":
        if(%arguments $= "")
        {
            %client.chatMessage("Replace Help");
            return;
        }

        %index = firstWord(%arguments) - 1;
        %replace = restWords(%arguments);
        if(IndexList_Get(%data,"Filter",%index) $= "")
        {
            %client.chatMessage("\c5"@ %index + 1 SPC "does not exist");
            return;
        }

        if(%replace $= "")
        {
            %client.chatMessage("\c3Removed replacement" SPC ChatFilter_FilterFeedback("Filter",%index));
        }
        %data.filterReplace[%index] = %replace;
        if(%replace !$= "")
        {
            %client.chatMessage("\c3Set replacement" SPC ChatFilter_FilterFeedback("Filter",%index));
        }

        ServerGroup.DataInstance_ListSave();
    case "Remove":
        if(%arguments $= "")
        {
            %client.chatMessage("Remove Help");
            return;
        }

        if(getSubStr(%arguments,0,1) $= "!")
        {
            %index = getSubStr(%arguments,1,999999) - 1;
            %list = "AntiFilter";
            %name = "!";
        }
        else
        {
            %index = %arguments - 1;
            %list = "Filter";
            %name = "";
        }

        if(IndexList_Get(%data,%list,%index) $= "")
        {
            %client.chatMessage("\c5" @ %name @ %index + 1 SPC "does not exist");
            return;
        }

        %client.chatMessage("\c3Removed" SPC ChatFilter_FilterFeedback(%list,%index));
        IndexList_Remove(%data,%list,%index);
        %data.filterReplace[%index] = "";
        ServerGroup.DataInstance_ListSave();
    case "List":
        if(getSubStr(%arguments,0,1) $= "!")
        {
            %value = getSubStr(%arguments,1,999999);
            %list = "AntiFilter";
            %name = "!";
        }
        else
        {
            %value = %arguments;
            %list = "Filter";
            %name = "";
        }

        %count = IndexList_Count(%data,%list);
        if(%count == 0)
        {
            %client.chatMessage("\c5" @ %name @ "Empty");
            return;
        }
        else
        {
            %client.chatMessage("\c5" @ %name @ "List:");
        }

        for(%i = 0; %i < %count; %i++)
        {
            %key = getField(IndexList_Get(%data,%list,%i),0);
            if(%value !$= "" && striPos(%key,%value) < 0 && striPos(%data.filterReplace[%i],%value) < 0)
            {
                continue;
            }
            %client.chatMessage(ChatFilter_FilterFeedback(%list,%i));
        }
    }
}

function ChatFilter_RepeatChar(%char,%num)
{
    %s = "";
    for(%i = 0; %i < %num; %i++)
    {
        %s = %s @ %char;
    }
    return %s;
}

function ChatFilter_RemoveRepeatChar(%text)
{
    %count = strLen(%text);
    for(%i = 0; %i < %count; %i++)
    {
        %char = getSubStr(%text,%i,1);
        if(%char $= %lastChar)
        {
            continue;
        }
        %newText = %newText @ %char;
        %lastChar = %char;
    }
    return %newText;
}

function ChatFilter_NoRepeatToNormal(%text,%start,%length)
{
    %charChanges = 0;
    %count = strLen(%text);
    for(%i = 0; %i < %count; %i++)
    {
        %char = getSubStr(%text,%i,1);
        if(%char $= %lastChar || %char $= " ")
        {
            continue;
        }
        %lastChar = %char;
        if(%charChanges == %start)
        {
            break;
        }
        %charChanges++;
    }

    %charChanges = 1;
    for(%j = %i; %j < %count; %j++)
    {
        %char = getSubStr(%text,%j,1);
        if(%char $= %lastChar || %char $= " ")
        {
            continue;
        }
        %lastChar = %char;
        %charChanges++;
        if(%charChanges == %length)
        {
            break;
        }
    }

    return %i SPC (%j - %i) + 1;
}

function ChatFilter_FindAllOccurances(%text, %filter)
{
    %pos = -1;
    while((%pos = striPos(%text,%filter,%pos+1)) >= 0)
    {
        %start = %start SPC %pos;
    }

    return lTrim(%start);
}

function ChatFilter_ResizeWord(%word,%newLength)
{
    %oldLength = strLen(%word);
    if(%newLength < %oldLength)
    {
        return getSubStr(%word,0,%newLength);
    }

    %diff = %newLength - %oldLength;
    if(%diff == 0)
    {
        return %word;
    }
    %allAdded = mFloor(%diff / %oldLength);
    %inOrderAdded = %diff % %oldLength;
    for(%i = 0; %i < %oldLength; %i++)
    {
        if(%inOrderAdded > %i)
        {
            %s = %s @ ChatFilter_RepeatCharacter(getSubStr(%word,%i,1), %allAdded + 2);
            continue;
        }
        %s = %s @ ChatFilter_RepeatCharacter(getSubStr(%word,%i,1), %allAdded + 1);
    }
}

function ChatFilter_Replace(%string,%start,%length,%replace)
{
    %replace = ChatFilter_ResizeWord(%replace,%length);
    return getSubStr(%string,0,%start) @ %replace @ getSubStr(%string, %start + %length, 999999);
}

function ChatFilter_FilterMessage(%text)
{
    %processedText = " " @ %text @ " ";
    %data = ServerGroup.DataInstance($DataInstance::ChatFilter);
    %count = IndexList_Count(%data,"AntiFilter");
    %wordCount = getWordCount(%text);
    for(%i = 0; %i < %count; %i++)
    {
        %antiFilter = getField(IndexList_Get(%data,"AntiFilter",%i),0);
        %antiFilterLength = strLen(%antiFilter);

        %processedText = strReplace(%processedText," " @ %antiFilter @ " "," " @ ChatFilter_RepeatChar(".",%antiFilterlength) @ " ");
    }
    %processedText = ChatFilter_RemoveRepeatChar(strReplace(%processedText," ",""));

    %count = IndexList_Count(%data,"Filter");
    for(%i = 0; %i < %count; %i++)
    {
        %filter = IndexList_Get(%data,"Filter",%i);
        %filterNoRepeat = getField(%filter,1);
        %filterNoRepeatLength = strLen(%filterNoRepeat);
        %occurances = ChatFilter_FindAllOccurances(%processedText, %filterNoRepeat);

        %replace = %data.filterReplace[%i];
        %occuranceCount = getWordCount(%occurances);
        if(%occuranceCount > 0 && %replace $= "")
        {
            return "";
        }

        for(%j = 0; %j < %occuranceCount; %j++)
        {
            %startAndLength = ChatFilter_NoRepeatToNormal(%text,getWord(%occurances,%j),%filterNoRepeatLength);
            %text = ChatFilter_Replace(%text,getWord(%startAndLength,0),getWord(%startAndLength,1),%replace);
        }
    }
    return %text;
}

package chatFilter
{
    function serverCmdMessageSent(%client, %text)
    {  
        %text = ChatFilter_FilterMessage(%text);
        if(%text $= "")
        {
            return "";
        }
        return Parent::serverCmdMessageSent(%client,%text);
    }
};
activatePackage("chatFilter");
