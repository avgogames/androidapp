package com.avgogames.codesprout.core.level

import com.avgogames.codesprout.core.model.BlockType
import com.avgogames.codesprout.core.model.BlockType.CALL_MAGIC
import com.avgogames.codesprout.core.model.BlockType.IF_PATH
import com.avgogames.codesprout.core.model.BlockType.MOVE
import com.avgogames.codesprout.core.model.BlockType.REPEAT
import com.avgogames.codesprout.core.model.BlockType.REPEAT_UNTIL_GOAL
import com.avgogames.codesprout.core.model.BlockType.TURN_LEFT
import com.avgogames.codesprout.core.model.BlockType.TURN_RIGHT
import com.avgogames.codesprout.core.model.Direction
import com.avgogames.codesprout.core.model.Direction.DOWN
import com.avgogames.codesprout.core.model.Direction.LEFT
import com.avgogames.codesprout.core.model.Direction.RIGHT
import com.avgogames.codesprout.core.model.Direction.UP
import com.avgogames.codesprout.core.model.Look
import com.avgogames.codesprout.core.model.Program
import com.avgogames.codesprout.core.model.program

/**
 * All built-in worlds and levels. Each world introduces one programming idea:
 * sequences, loops, functions, then conditions. Maps use the legend in
 * [com.avgogames.codesprout.core.model.Board.parse].
 */
object LevelCatalog {
    // Lazy, because the world builders below read palette constants declared later in this object.
    val worlds: List<World> by lazy { listOf(firstSteps(), loopGarden(), magicBlocks(), smartSprout()) }

    val levels: List<Level> by lazy { worlds.flatMap { it.levels } }

    private val byId: Map<String, Level> by lazy { levels.associateBy { it.id } }

    fun level(id: String): Level? = byId[id]

    fun next(level: Level): Level? = levels.getOrNull(levels.indexOf(level) + 1)

    private class WorldScope(private val worldIndex: Int) {
        val levels = mutableListOf<Level>()

        @Suppress("LongParameterList")
        fun level(
            title: String,
            story: String,
            hint: String,
            facing: Direction,
            palette: List<BlockType>,
            par: Int,
            maxBlocks: Int? = null,
            map: List<String>,
            solution: Program,
        ) {
            val number = levels.size + 1
            levels += Level(
                id = "w${worldIndex + 1}-l$number",
                worldIndex = worldIndex,
                number = number,
                title = title,
                story = story,
                hint = hint,
                map = map,
                facing = facing,
                palette = palette,
                par = par,
                maxBlocks = maxBlocks,
                solution = solution,
            )
        }
    }

    private fun world(index: Int, title: String, tagline: String, concept: Concept, build: WorldScope.() -> Unit) =
        World(index, title, tagline, concept, WorldScope(index).apply(build).levels.toList())

    private val BASIC = listOf(MOVE, TURN_LEFT, TURN_RIGHT)
    private val LOOPS = BASIC + REPEAT
    private val MAGIC = BASIC + CALL_MAGIC
    private val MAGIC_LOOPS = LOOPS + CALL_MAGIC

    // ---------------------------------------------------------------- World 1: sequences

    private fun firstSteps() = world(
        index = 0,
        title = "First Steps",
        tagline = "Give Sprout instructions, one at a time.",
        concept = Concept(
            name = "Sequences",
            explanation = "A program is a list of instructions. Sprout follows them from top to bottom, one at a time, exactly as you wrote them.",
            newBlocks = BASIC,
        ),
    ) {
        level(
            title = "Hello, Sprout!",
            story = "Hi! I'm Sprout. Can you help me walk to my flower?",
            hint = "Tap Move four times, then press Play.",
            facing = RIGHT, palette = BASIC, par = 4,
            map = listOf(
                "#####",
                "S...G",
                "#####",
            ),
            solution = program { move(4) },
        )
        level(
            title = "Turn the Corner",
            story = "The path bends. I need to turn!",
            hint = "Move twice, turn right, then move twice more.",
            facing = RIGHT, palette = BASIC, par = 5,
            map = listOf(
                "#####",
                "#S..#",
                "###.#",
                "###G#",
                "#####",
            ),
            solution = program { move(2); turnRight(); move(2) },
        )
        level(
            title = "Seed Snack",
            story = "Yum, seeds! Pick up every seed before you reach the flower.",
            hint = "Walking over a seed picks it up.",
            facing = RIGHT, palette = BASIC, par = 5,
            map = listOf(
                "#####",
                "#S*.#",
                "###*#",
                "###G#",
                "#####",
            ),
            solution = program { move(2); turnRight(); move(2) },
        )
        level(
            title = "Left Is Right Here",
            story = "This time the path turns the other way.",
            hint = "Turn left makes me face up when I'm facing right.",
            facing = RIGHT, palette = BASIC, par = 5,
            map = listOf(
                "#####",
                "###G#",
                "###.#",
                "#S.*#",
                "#####",
            ),
            solution = program { move(2); turnLeft(); move(2) },
        )
        level(
            title = "Wiggle Walk",
            story = "A wiggly path! Right, left, right, left…",
            hint = "Turns don't move me. They only change the way I face.",
            facing = RIGHT, palette = BASIC, par = 11,
            map = listOf(
                "######",
                "#S.###",
                "##..##",
                "###.*#",
                "####G#",
                "######",
            ),
            solution = program {
                move(); turnRight(); move(); turnLeft(); move(); turnRight()
                move(); turnLeft(); move(); turnRight(); move()
            },
        )
        level(
            title = "Around the Pond",
            story = "I can't swim! Let's walk around the pond.",
            hint = "Water is like a hedge: I can't walk on it.",
            facing = RIGHT, palette = BASIC, par = 10,
            map = listOf(
                "######",
                "#S..*#",
                "#~~~.#",
                "#G...#",
                "######",
            ),
            solution = program { move(3); turnRight(); move(2); turnRight(); move(3) },
        )
        level(
            title = "Look Up",
            story = "Oops, I'm facing the wrong way. Turn me first!",
            hint = "Look at my eyes to see which way I'm facing.",
            facing = UP, palette = BASIC, par = 9,
            map = listOf(
                "#####",
                "#G*.#",
                "###.#",
                "#S..#",
                "#####",
            ),
            solution = program { turnRight(); move(2); turnLeft(); move(2); turnLeft(); move(2) },
        )
        level(
            title = "Turn Around",
            story = "There's a seed behind a corner. Go get it, then come back!",
            hint = "Two turns in a row make me face the other way.",
            facing = RIGHT, palette = BASIC, par = 8,
            map = listOf(
                "#####",
                "#*###",
                "#S.G#",
                "#####",
            ),
            solution = program { turnLeft(); move(); turnLeft(); turnLeft(); move(); turnLeft(); move(2) },
        )
    }

    // ---------------------------------------------------------------- World 2: loops

    private fun loopGarden() = world(
        index = 1,
        title = "Loop Garden",
        tagline = "Do it again, and again, and again.",
        concept = Concept(
            name = "Loops",
            explanation = "A Repeat block runs the blocks inside it again and again. Instead of seven Move blocks, use one Move inside a Repeat 7.",
            newBlocks = listOf(REPEAT),
        ),
    ) {
        level(
            title = "The Long Road",
            story = "Such a long road! You only have two blocks.",
            hint = "Put Move inside Repeat, then tap the number until it says 7.",
            facing = RIGHT, palette = LOOPS, par = 2, maxBlocks = 2,
            map = listOf(
                "########",
                "S......G",
                "########",
            ),
            solution = program { repeat(7) { move() } },
        )
        level(
            title = "Seed Row",
            story = "Seeds in a row. A loop can pick them all up.",
            hint = "Count the squares between me and the flower.",
            facing = RIGHT, palette = LOOPS, par = 2, maxBlocks = 3,
            map = listOf(
                "#######",
                "S*.*.*G",
                "#######",
            ),
            solution = program { repeat(6) { move() } },
        )
        level(
            title = "Big Steps",
            story = "Two straight roads. Two loops!",
            hint = "One loop for the first road, a turn, then a loop for the second road.",
            facing = RIGHT, palette = LOOPS, par = 5, maxBlocks = 6,
            map = listOf(
                "#######",
                "#S.*..#",
                "#####.#",
                "#####*#",
                "#####G#",
                "#######",
            ),
            solution = program { repeat(4) { move() }; turnRight(); repeat(3) { move() } },
        )
        level(
            title = "Down the Stairs",
            story = "Step, turn, step, turn… do you see a pattern?",
            hint = "Find the part that repeats. Put it inside a loop.",
            facing = RIGHT, palette = LOOPS, par = 6, maxBlocks = 7,
            map = listOf(
                "#######",
                "#S.####",
                "##..###",
                "###*.##",
                "####.G#",
                "#######",
            ),
            solution = program {
                repeat(3) { move(); turnRight(); move(); turnLeft() }
                move()
            },
        )
        level(
            title = "Up the Hill",
            story = "Let's climb! Seeds on every step.",
            hint = "Move, turn left, move, turn right. Then do it again!",
            facing = RIGHT, palette = LOOPS, par = 5, maxBlocks = 6,
            map = listOf(
                "#######",
                "#####G#",
                "####*.#",
                "###*.##",
                "##*.###",
                "#S.####",
                "#######",
            ),
            solution = program { repeat(4) { move(); turnLeft(); move(); turnRight() } },
        )
        level(
            title = "Loop in a Loop",
            story = "Each step is two squares long now.",
            hint = "A loop can go inside another loop.",
            facing = RIGHT, palette = LOOPS, par = 7, maxBlocks = 8,
            map = listOf(
                "#######",
                "#S.*###",
                "###.###",
                "###.*.#",
                "#####.#",
                "#####G#",
                "#######",
            ),
            solution = program {
                repeat(2) {
                    repeat(2) { move() }
                    turnRight()
                    repeat(2) { move() }
                    turnLeft()
                }
            },
        )
        level(
            title = "Garden Fence",
            story = "Walk along the fence. Every side is the same!",
            hint = "Walk one side and turn. Repeat that.",
            facing = RIGHT, palette = LOOPS, par = 4, maxBlocks = 8,
            map = listOf(
                "#######",
                "#S...*#",
                "#.###.#",
                "#.###.#",
                "#.###.#",
                "#G...*#",
                "#######",
            ),
            solution = program { repeat(3) { repeat(4) { move() }; turnRight() } },
        )
        level(
            title = "Rows of Seeds",
            story = "Time to collect the whole garden, row by row.",
            hint = "Use a loop for each long row.",
            facing = RIGHT, palette = LOOPS, par = 12, maxBlocks = 14,
            map = listOf(
                "#######",
                "#S.*.*#",
                "#*.*..#",
                "#..*.G#",
                "#######",
            ),
            solution = program {
                repeat(4) { move() }; turnRight(); move(); turnRight()
                repeat(4) { move() }; turnLeft(); move(); turnLeft()
                repeat(4) { move() }
            },
        )
    }

    // ---------------------------------------------------------------- World 3: functions

    private fun magicBlocks() = world(
        index = 2,
        title = "Magic Blocks",
        tagline = "Teach Sprout a new trick, then use it again.",
        concept = Concept(
            name = "Functions",
            explanation = "The Magic block is a trick you invent. Put blocks inside it once, then use Magic anywhere to run them all. Programmers call this a function.",
            newBlocks = listOf(CALL_MAGIC),
        ),
    ) {
        level(
            title = "Your First Trick",
            story = "Teach me a trick: walk two squares and turn right.",
            hint = "Open the Magic tab and build: Move, Move, Turn right. Then use Magic three times.",
            facing = RIGHT, palette = MAGIC, par = 7, maxBlocks = 8,
            map = listOf(
                "#####",
                "#S.*#",
                "#G#.#",
                "#*..#",
                "#####",
            ),
            solution = program {
                magic { move(2); turnRight() }
                callMagic(); callMagic(); callMagic(); move()
            },
        )
        level(
            title = "Step Trick",
            story = "Every stair is the same. Make it a trick!",
            hint = "Magic: Move, Turn left, Move, Turn right.",
            facing = RIGHT, palette = MAGIC, par = 8, maxBlocks = 9,
            map = listOf(
                "#######",
                "#####G#",
                "####..#",
                "###*.##",
                "##..###",
                "#S*####",
                "#######",
            ),
            solution = program {
                magic { move(); turnLeft(); move(); turnRight() }
                callMagic(); callMagic(); callMagic(); callMagic()
            },
        )
        level(
            title = "Hop the Rocks",
            story = "Rocks on the road! Teach me how to hop around one.",
            hint = "Magic: go up, over two squares, and back down. Use it at each rock.",
            facing = RIGHT, palette = MAGIC, par = 14, maxBlocks = 16,
            map = listOf(
                "###########",
                "##...#...##",
                "#S.#..*#.G#",
                "###########",
            ),
            solution = program {
                magic { turnLeft(); move(); turnRight(); move(2); turnRight(); move(); turnLeft() }
                move(); callMagic(); move(2); callMagic(); move()
            },
        )
        level(
            title = "Flower Beds",
            story = "A seed at the end of each path. Fetch them!",
            hint = "Magic: walk to the end, turn around, walk back. Turn left between trips.",
            facing = UP, palette = MAGIC_LOOPS, par = 11, maxBlocks = 16,
            map = listOf(
                "#######",
                "###*###",
                "###.###",
                "#G.S.*#",
                "###.###",
                "###*###",
                "#######",
            ),
            solution = program {
                magic { repeat(2) { move() }; turnRight(); turnRight(); repeat(2) { move() } }
                repeat(3) { callMagic(); turnLeft() }
                move(2)
            },
        )
        level(
            title = "Big Flower",
            story = "My flower is right here! But first, fetch all four seeds.",
            hint = "Use your fetching trick inside a loop.",
            facing = UP, palette = MAGIC_LOOPS, par = 9, maxBlocks = 12,
            map = listOf(
                "#########",
                "####*####",
                "####.####",
                "####.####",
                "#*..@..*#",
                "####.####",
                "####.####",
                "####*####",
                "#########",
            ),
            solution = program {
                magic { repeat(3) { move() }; turnRight(); turnRight(); repeat(3) { move() } }
                repeat(4) { callMagic(); turnLeft() }
            },
        )
    }

    // ---------------------------------------------------------------- World 4: conditions

    private val SMART_BASIC = listOf(MOVE, REPEAT_UNTIL_GOAL)
    private val SMART = listOf(MOVE, TURN_LEFT, TURN_RIGHT, REPEAT_UNTIL_GOAL, IF_PATH)

    private fun smartSprout() = world(
        index = 3,
        title = "Smart Sprout",
        tagline = "Sprout looks around and decides.",
        concept = Concept(
            name = "Conditions",
            explanation = "\"Repeat until flower\" keeps going until Sprout gets there. \"If path\" lets Sprout look first: if there is a path, do one thing, else do another.",
            newBlocks = listOf(REPEAT_UNTIL_GOAL, IF_PATH),
        ),
    ) {
        level(
            title = "Until the Flower",
            story = "No counting needed! Keep moving until we get there.",
            hint = "Put Move inside Repeat until flower.",
            facing = RIGHT, palette = SMART_BASIC, par = 2, maxBlocks = 2,
            map = listOf(
                "#########",
                "S*..*..*G",
                "#########",
            ),
            solution = program { repeatUntilGoal { move() } },
        )
        level(
            title = "Snail Shell",
            story = "A twisty path. I'll look before I walk.",
            hint = "If path ahead: Move. Else: Turn right. Put that inside Repeat until flower.",
            facing = RIGHT, palette = SMART, par = 4, maxBlocks = 5,
            map = listOf(
                "#######",
                "#S....#",
                "#####.#",
                "#..G#.#",
                "#.###.#",
                "#.....#",
                "#######",
            ),
            solution = program { repeatUntilGoal { ifPath(Look.AHEAD, then = { move() }, otherwise = { turnRight() }) } },
        )
        level(
            title = "Other Way Round",
            story = "This shell twists the other way.",
            hint = "Same idea, but turn left when there is no path ahead.",
            facing = LEFT, palette = SMART, par = 4, maxBlocks = 5,
            map = listOf(
                "#######",
                "#....S#",
                "#.#####",
                "#*#G..#",
                "#.###.#",
                "#....*#",
                "#######",
            ),
            solution = program { repeatUntilGoal { ifPath(Look.AHEAD, then = { move() }, otherwise = { turnLeft() }) } },
        )
        level(
            title = "Left or Right?",
            story = "Sometimes the path goes left, sometimes right!",
            hint = "Put an If inside the Else part. Tap \"ahead\" on an If block to make it look left.",
            facing = RIGHT, palette = SMART, par = 6, maxBlocks = 7,
            map = listOf(
                "#######",
                "#S..###",
                "###.###",
                "###.*.#",
                "#####.#",
                "##G...#",
                "#######",
            ),
            solution = smartWalker(),
        )
        level(
            title = "Hedge Maze",
            story = "A maze! Will your smart program still work?",
            hint = "Your program from the last level might already solve it.",
            facing = DOWN, palette = SMART, par = 6, maxBlocks = 7,
            map = listOf(
                "#######",
                "#S#G..#",
                "#.###*#",
                "#.#...#",
                "#*#.###",
                "#...###",
                "#######",
            ),
            solution = smartWalker(),
        )
        level(
            title = "The Grand Maze",
            story = "The biggest garden of all. You can do it!",
            hint = "One smart program can solve any path that has no forks.",
            facing = RIGHT, palette = SMART, par = 6, maxBlocks = 7,
            map = listOf(
                "#########",
                "#S.....*#",
                "#######.#",
                "#*......#",
                "#.#######",
                "#.....*.#",
                "#######.#",
                "#G......#",
                "#########",
            ),
            solution = smartWalker(),
        )
    }

    /** Follows any corridor without forks: go straight when possible, otherwise turn toward the path. */
    private fun smartWalker() = program {
        repeatUntilGoal {
            ifPath(
                Look.AHEAD,
                then = { move() },
                otherwise = {
                    ifPath(Look.LEFT, then = { turnLeft() }, otherwise = { turnRight() })
                },
            )
        }
    }
}
