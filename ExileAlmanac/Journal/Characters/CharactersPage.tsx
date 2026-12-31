import { Link } from 'react-router-dom';
import { formatDate, formatDuration, plural } from '../../Ui/format';
import { Page, Section } from '../../Ui/Page';
import { Notice, QueryView } from '../../Ui/QueryView';
import { LevelCurves } from './LevelCurves';
import { MyCharacters } from './Listing/Listing';

export const CharactersPage = () => {
    const [characters] = MyCharacters.use();
    return (
        <Page title='Characters' lead='The characters you marked as yours, with how fast each one levelled.' actions={<Link to='/log'>Add a character</Link>}>
            <QueryView result={characters} empty={<Notice title='No characters yet' actions={<Link to='/log'>Choose your characters</Link>}>The game log also names the people you play with, so tell the almanac which names are yours.</Notice>}>
                {rows => (
                    <>
                        <Section title='Level against time played' note='A steeper line is a faster climb. Time in town counts.'>
                            <LevelCurves characters={rows} />
                        </Section>
                        <Section title='Roster'>
                            <div className='table-scroll'>
                                <table className='ledger'>
                                    <thead><tr><th>Name</th><th>Class</th><th className='r'>Level</th><th className='r'>Played</th><th className='r'>In town</th><th className='r'>Maps</th><th className='r'>Deaths</th><th>Last seen</th></tr></thead>
                                    <tbody>
                                        {rows.map(character => (
                                            <tr key={character.id}>
                                                <td><Link to={`/characters/${encodeURIComponent(character.id)}`}>{character.id}</Link></td>
                                                <td>{character.class}</td>
                                                <td className='r'>{character.level || ''}</td>
                                                <td className='r'>{formatDuration(character.playedSeconds)}</td>
                                                <td className='r'>{character.playedSeconds > 0 && `${Math.round(100 * character.townSeconds / character.playedSeconds)}%`}</td>
                                                <td className='r'>{character.maps || ''}</td>
                                                <td className='r bad' aria-label={plural(character.deaths, 'death')}>{character.deaths || ''}</td>
                                                <td className='quiet'>{character.lastSeenAt && `${formatDate(character.lastSeenAt)}, ${character.lastArea}`}</td>
                                            </tr>
                                        ))}
                                    </tbody>
                                </table>
                            </div>
                        </Section>
                    </>
                )}
            </QueryView>
        </Page>
    );
};
