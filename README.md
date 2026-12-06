# Touhou Fuujinroku

Vitrine técnica de arquitetura de gameplay em **Godot 4.7.2 .NET e C#**, usando um shoot ’em up vertical inspirado em Touhou como cenário. O Level 1 demonstra o fluxo inteiro de uma partida, do menu às seis ondas de inimigos e ao confronto com Cirno. A estrutura permite acompanhar como uma decisão de design da fase vira comportamento em jogo, desde o roteiro de spawn até a pontuação no HUD.

## Como executar

Use o **Godot 4.7.2 na edição .NET** e o **SDK do .NET 8**. Importe `project.godot` no editor, aguarde a importação dos recursos e pressione **F5** para abrir o menu principal. Para testar Cirno diretamente, abra [DebugLevel.tscn](Levels/DebugLevel/DebugLevel.tscn) e pressione **F6**. Essa cena usa um roteiro vazio e deixa o combate disponível desde o início.

| Ação | Tecla |
| --- | --- |
| Mover | WASD ou setas |
| Atirar | Espaço ou botão esquerdo do mouse |
| Foco | Shift |
| Pausar | Esc |
| Alternar tela cheia | F11 |

## Como os sistemas se conectam

```mermaid
flowchart TD
    Menu["Menu principal"] --> Scenes["SceneController"]
    Scenes --> Level["Level / Level01.tscn"]
    Level --> Director["WaveDirector"]
    Script["Level01WaveScript"] -->|"tempo, formação e trajetória"| Director
    Director --> Fairies["Fadas"]
    Director -->|"última onda liberada"| Level
    Level -->|"inicia o encontro"| Boss["Cirno"]
    Player["Reimu"] -->|"vidas e game over"| Level
    Fairies -->|"pontos via WaveDirector"| Level
    Boss -->|"pontos e fim da fase"| Level
    Level --> HUD["HUD"]
    Level --> Pool["ProjectilePool da fase"]
    Player -->|"arma usa o pool"| Pool
    Fairies -->|"armas usam o pool"| Pool
    Boss -->|"armas usam o pool"| Pool
```

### A cena monta a fase

[Level01.tscn](Levels/Level01/Level01.tscn) reúne jogador, diretor de ondas, chefe, HUD e pool. As referências ficam no Inspector via `[Export]`, junto a parâmetros como prefabs e tempos. [Level](Levels/Level.cs) inicializa e distribui o pool, encaminha vidas e pontos ao HUD e decide quando encerrar a partida. [Level01](Levels/Level01/Level01.cs) escolhe o roteiro. Essa divisão permite inspecionar a montagem da fase no editor e manter o fluxo compartilhado em C#.

### O roteiro descreve as ondas e o diretor as executa

[WaveScript](Entities/Enemies/Spawning/WaveScript.cs) produz eventos ordenados com tempo, quantidade, intervalo, trajetória e identificador de inimigo. [PathPattern](Entities/Enemies/Spawning/PathPattern.cs) descreve linhas, polilinhas, ondas senoidais e órbitas em coordenadas relativas à área de jogo. O [WaveDirector](Entities/Enemies/Spawning/WaveDirector.cs) avança no passo de física, resolve cada identificador para um `PackedScene` e cria um caminho e um seguidor por inimigo. Assim, cada instância mantém seu próprio progresso, mesmo quando compartilha a formação.

O diretor distingue o último spawn da saída do último inimigo. O Level 1 usa o segundo evento para iniciar Cirno, inclusive quando as fadas sobreviventes terminam suas trajetórias. As primeiras três ondas usam fadas pequenas. As três seguintes combinam fadas pequenas e vermelhas e variam a pressão com diagonais, zigue-zague e órbita. [Roteiro do Level 1](Levels/Level01/Level01WaveScript.cs)

### Combate por composição e contratos

Os [componentes](Components/) concentram estado e efeitos reutilizáveis. `HealthComponent` controla vida e emite a morte, `SpeedComponent` concentra a velocidade e `DamageFlashComponent` dá retorno visual ao acerto. As fadas usam [GenericEnemy](Entities/Enemies/GenericEnemies/GenericEnemy.cs) com componentes e armas configurados por cena. [Cirno](Entities/Enemies/Bosses/Cirno/Cirno.cs) tem movimento e ciclo de ataques próprios e compartilha os mesmos contratos de dano e pontuação.

As camadas e máscaras do Godot filtram colisões. Ao detectar um acerto, o projétil chama `IDamageable`. Na morte, `IScoreable` entrega o valor em pontos, que a fase repassa ao HUD. As armas recebem `IProjectilePool` e definem o padrão, a cadência e o prefab do tiro. [Contratos de gameplay](Interfaces/)

O [pool](Entities/Projectile/ProjectilePool.cs) pertence à fase e mantém uma fila por prefab. Alguns projéteis são preparados na entrada e o pool cresce quando a fila está vazia. Ao devolver um tiro, o pool desliga processamento e colisão. Isso reduz a criação de nós durante rajadas e mantém os projéteis vinculados ao ciclo de vida da fase.

### Vidas, interface e troca de cena

[PlayableCharacter](Entities/PlayableCharacters/PlayableCharacter.cs) concentra movimento, foco, leitura de disparo e invulnerabilidade. Reimu define a apresentação e a formação da arma. [PlayerHealthComponent](Components/PlayerHealthComponent.cs) controla vidas e o tempo de respawn. Na morte, o [PlayfieldClearer](Levels/Tools/PlayfieldClearer.cs) cancela os grupos de spawn ativos, remove as fadas presentes e devolve os tiros ao pool fora do callback de colisão. Os grupos futuros mantêm o horário do roteiro. Quando as vidas acabam ou Cirno é derrotada, a fase solicita o retorno ao menu.

[SceneController](Global/Controllers/SceneController.cs) é um autoload que carrega e mantém `PackedScene` em cache, coordena o fade e troca a instância ativa na thread principal. O [menu de pausa](UI/Menu/PauseMenu/PauseMenu.cs) continua processando com a árvore pausada e reinicia a partida recarregando a cena. [AudioSettings](Global/Settings/Audio/AudioSettings.cs) aplica volumes aos buses de música e efeitos e salva as preferências em `user://settings.cfg`.

## Onde mexer

| Para alterar | Ponto de entrada |
| --- | --- |
| Tempos, formações e quantidade de inimigos | [Level01WaveScript.cs](Levels/Level01/Level01WaveScript.cs) |
| Prefabs disponíveis e composição da fase | [Level01.tscn](Levels/Level01/Level01.tscn) |
| Cadência e formato dos ataques | [Armas de inimigos](Entities/Enemies/GenericEnemies/Weapons/) e [ataques de Cirno](Entities/Enemies/Bosses/Cirno/) |
| Colisões, controles e autoloads | [project.godot](project.godot) |

O ponto de extensão para novas formações é o roteiro. Para um novo tipo de fada, o ponto de extensão é o prefab registrado no diretor. A integração do chefe continua explícita em `Level`, cuja referência atual é do tipo `Cirno`.

[Licença MIT do repositório](LICENSE)
