import { useState } from 'react';
import { Link } from 'react-router-dom';
import { Button } from '@cratis/components/Common';
import { Page, Section } from '../Ui/Page';
import { Asking } from './Answering/Asking';
import { FindAssistantBridge } from './Connecting/Connecting';

const build = 'dotnet build ExileAlmanac.Mcp/ExileAlmanac.Mcp.csproj';
const Snippet = ({ label, text }: { label: string; text: string }) => {
    const [message, setMessage] = useState('');
    const copy = async () => {
        try {
            await navigator.clipboard.writeText(text);
            setMessage('Config copied.');
        } catch {
            setMessage('Could not copy. Select and copy the config below.');
        }
    };
    return (
        <>
            <div className='page-actions'><Button outlined label={label} onClick={() => void copy()} /></div>
            {message && <p className='quiet' role='status'>{message}</p>}
            <pre><code>{text}</code></pre>
        </>
    );
};

export const AskPage = () => {
    const [bridge] = FindAssistantBridge.use();
    const server = { command: 'dotnet', args: [bridge.data?.path ?? '', window.location.origin] };
    const config = JSON.stringify({ mcpServers: { 'exile-almanac': server } }, null, 2);
    const vsCode = JSON.stringify({ servers: { 'exile-almanac': { type: 'stdio', ...server } } }, null, 2);
    return (
        <Page title='Ask your almanac' lead='Ask about your own play and check the answer against your records.'>
            <Asking />
            <div className='ask'>
                <Section title='Connect an outside assistant'>
                    {bridge.data && !bridge.data.built && <>
                        <p>A small program connects your assistant to the almanac. It is not built yet. Run this in the project folder, then open this page again:</p>
                        <pre><code>{build}</code></pre>
                    </>}
                    <p>Copy the config for your assistant below. It already holds the right paths for this machine. If your config file has servers from before, add just the <code>exile-almanac</code> entry.</p>
                    <p>Leave the almanac running while you ask. Your assistant starts the connection itself, on this machine only.</p>
                </Section>
                <Section title='Claude Desktop, Claude Code and pi'>
                    <ul className='facts'>
                        <li><strong>Claude Desktop:</strong> open Settings, Developer, Edit Config. Add the snippet to <code>claude_desktop_config.json</code>, then quit and reopen Claude.</li>
                        <li><strong>Claude Code:</strong> use <code>.mcp.json</code> in a trusted project, then restart Claude Code and approve the server when asked.</li>
                        <li><strong>pi:</strong> with the <code>pi-mcp-adapter</code> extension, add the snippet to an approved project <code>.mcp.json</code> and reload pi.</li>
                    </ul>
                    <Snippet label='Copy Claude and pi config' text={config} />
                </Section>
                <Section title='VS Code'>
                    <p>Run <strong>MCP: Open User Configuration</strong> from the Command Palette and add the snippet. Start the server when VS Code asks.</p>
                    <Snippet label='Copy VS Code config' text={vsCode} />
                </Section>
                <Section title='What your assistant can read'>
                    <p>It can read session and week debriefs, a briefing since a date, claimed characters, deaths, map times and personal bests, drops and rates, session plans, build versions, gear history, crafts, the currency exchange, item prices, counted vault worth, recorded sales, what you save for and your league story. It cannot edit the almanac, control the game, or read arbitrary files through this bridge.</p>
                    <p>Your assistant provider receives the tool results it uses and may keep them. Only configure a client you trust. ChatGPT’s hosted connector cannot reach this local bridge.</p>
                </Section>
                <Section title='Questions to try'>
                    <ul className='facts'>
                        <li>What stood out last week compared with my earlier weeks? Cite the debrief.</li>
                        <li>Where did my character die most recently, and what does the log actually say?</li>
                        <li>What moved in price while I played, and which records support that?</li>
                        <li>Is my farming strategy worth it, and have I counted enough maps to say?</li>
                        <li>What did I change in my build or gear before I started dying more?</li>
                        <li>What happened since last Monday?</li>
                    </ul>
                    <p>If your assistant offers saved prompts, try “Review my last session”, “What should I do differently next week” or “Is this strategy worth it”.</p>
                </Section>
                <Section title='Share a debrief instead'>
                    <p>Open a recorded session or week, copy or download its Markdown, and review it before sharing. Ask your assistant to cite the links in the note.</p>
                    <div className='page-actions'><Link to='/sessions'>Open Sessions</Link><Link to='/weeks'>Open Weeks</Link></div>
                </Section>
            </div>
        </Page>
    );
};
