import { Link, useParams } from 'react-router-dom';
import { Button } from '@cratis/components/Common';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { formatDateTime, formatDuration, formatWhole } from '../../Ui/format';
import { Figure, Figures, Page, Section } from '../../Ui/Page';
import { Notice, QueryView } from '../../Ui/QueryView';
import { LevelCurves } from './LevelCurves';
import { type CharacterSummary, type LevelPoint, MyCharacters } from './Listing/Listing';
import { ReleaseCharacter } from './Releasing/Releasing';

interface LevelRow extends LevelPoint { took: number }

const withTimes = (curve: LevelPoint[]): LevelRow[] =>
    curve.map((point, index) => ({ ...point, took: index === 0 ? point.playedSeconds : point.playedSeconds - curve[index - 1].playedSeconds })).reverse();

const Release = ({ character }: { character: CharacterSummary }) => {
    const [command, setValues] = ReleaseCharacter.use({ name: character.id });
    const [confirm] = useConfirmationDialog('Release this character?', `${character.id} no longer counts as yours. What was recorded is kept, and you can add the character again from the game log.`, DialogButtons.YesNo);
    const release = async () => {
        if (await confirm() !== DialogResult.Yes) return;
        setValues({ ...command, name: character.id } as ReleaseCharacter);
        await command.execute();
    };
    return <Button variant='outline' tone='neutral' size='small' label='Release character' onClick={() => void release()} />;
};

export const CharacterPage = () => {
    const { name = '' } = useParams();
    const [characters] = MyCharacters.use();
    const character = characters.data?.find(candidate => candidate.id === name);
    return (
        <Page title={name} lead={character && [character.class, character.level > 0 && `level ${character.level}`].filter(Boolean).join(', ')} actions={character && <Release character={character} />}>
            <QueryView result={{ ...characters, data: character ? [character] : [] }} empty={<Notice title='This is not one of your characters' actions={<Link to='/characters'>See your characters</Link>}>Add it from the game log page if it is yours.</Notice>}>
                {([known]) => (
                    <>
                        <Figures>
                            <Figure label='Played' value={formatDuration(known.playedSeconds)} />
                            <Figure label='In town or hideout' value={formatDuration(known.townSeconds)} />
                            <Figure label='Maps' value={formatWhole(known.maps)} />
                            <Figure label='Deaths' value={formatWhole(known.deaths)} />
                            {known.deaths > 0 && <Figure label='Played per death' value={formatDuration(known.playedSeconds / known.deaths)} />}
                        </Figures>
                        <Section title='The climb'><LevelCurves characters={[known]} /></Section>
                        {known.curve.length > 0 && (
                            <Section title='Level by level'>
                                <div className='table-scroll'>
                                    <table className='ledger'>
                                        <thead><tr><th className='r'>Level</th><th className='r'>Took</th><th className='r'>Played by then</th><th>Where</th><th>When</th></tr></thead>
                                        <tbody>
                                            {withTimes(known.curve).map(point => (
                                                <tr key={`${point.level}:${point.playedSeconds}`}>
                                                    <td className='r'>{point.level}</td><td className='r'>{formatDuration(point.took)}</td><td className='r'>{formatDuration(point.playedSeconds)}</td>
                                                    <td>{point.areaName}</td><td className='quiet'>{formatDateTime(point.at)}</td>
                                                </tr>
                                            ))}
                                        </tbody>
                                    </table>
                                </div>
                            </Section>
                        )}
                    </>
                )}
            </QueryView>
        </Page>
    );
};
